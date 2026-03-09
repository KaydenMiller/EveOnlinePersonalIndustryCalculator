using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;

namespace EveOnline.Esi.Client.Extensions.DependencyInjection;

public sealed class SqliteDistributedCache : IDistributedCache, IDisposable
{
    private const int PurgeInterval = 100;
    private readonly string _connectionString;
    private readonly ILogger<SqliteDistributedCache> _logger;
    private int _writeCount;

    public SqliteDistributedCache(string connectionString, ILogger<SqliteDistributedCache> logger)
    {
        _connectionString = connectionString;
        _logger = logger;
        InitializeDatabase();
    }

    private void InitializeDatabase()
    {
        using var connection = CreateConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS CacheEntries (
                Key TEXT PRIMARY KEY,
                Value BLOB NOT NULL,
                ExpiresAtUtc TEXT
            );
            PRAGMA journal_mode=WAL;
            """;
        cmd.ExecuteNonQuery();
    }

    private SqliteConnection CreateConnection()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "PRAGMA busy_timeout = 5000;";
        cmd.ExecuteNonQuery();
        return connection;
    }

    public byte[]? Get(string key)
    {
        using var connection = CreateConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT Value FROM CacheEntries WHERE Key = @key AND (ExpiresAtUtc IS NULL OR ExpiresAtUtc >= @now)";
        cmd.Parameters.AddWithValue("@key", key);
        cmd.Parameters.AddWithValue("@now", DateTime.UtcNow.ToString("O"));
        var result = cmd.ExecuteScalar();

        if (result is byte[] bytes)
        {
            _logger.LogDebug("L2 cache hit for {CacheKey} ({Bytes} bytes)", key, bytes.Length);
            return bytes;
        }

        _logger.LogDebug("L2 cache miss for {CacheKey}", key);
        return null;
    }

    public async Task<byte[]?> GetAsync(string key, CancellationToken token = default)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(token);
        await using var pragmaCmd = connection.CreateCommand();
        pragmaCmd.CommandText = "PRAGMA busy_timeout = 5000;";
        await pragmaCmd.ExecuteNonQueryAsync(token);

        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT Value FROM CacheEntries WHERE Key = @key AND (ExpiresAtUtc IS NULL OR ExpiresAtUtc >= @now)";
        cmd.Parameters.AddWithValue("@key", key);
        cmd.Parameters.AddWithValue("@now", DateTime.UtcNow.ToString("O"));
        var result = await cmd.ExecuteScalarAsync(token);

        if (result is byte[] bytes)
        {
            _logger.LogDebug("L2 cache hit for {CacheKey} ({Bytes} bytes)", key, bytes.Length);
            return bytes;
        }

        _logger.LogDebug("L2 cache miss for {CacheKey}", key);
        return null;
    }

    public void Set(string key, byte[] value, DistributedCacheEntryOptions options)
    {
        var expiresAt = ComputeExpiration(options);

        using var connection = CreateConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "INSERT OR REPLACE INTO CacheEntries (Key, Value, ExpiresAtUtc) VALUES (@key, @value, @expiresAt)";
        cmd.Parameters.AddWithValue("@key", key);
        cmd.Parameters.AddWithValue("@value", value);
        cmd.Parameters.AddWithValue("@expiresAt", expiresAt.HasValue ? expiresAt.Value.ToString("O") : DBNull.Value);
        cmd.ExecuteNonQuery();

        _logger.LogDebug("L2 cache write for {CacheKey} ({Bytes} bytes, expires {ExpiresAt})", key, value.Length, expiresAt?.ToString("O") ?? "never");

        PurgeIfNeeded();
    }

    public async Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default)
    {
        var expiresAt = ComputeExpiration(options);

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(token);
        await using var pragmaCmd = connection.CreateCommand();
        pragmaCmd.CommandText = "PRAGMA busy_timeout = 5000;";
        await pragmaCmd.ExecuteNonQueryAsync(token);

        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "INSERT OR REPLACE INTO CacheEntries (Key, Value, ExpiresAtUtc) VALUES (@key, @value, @expiresAt)";
        cmd.Parameters.AddWithValue("@key", key);
        cmd.Parameters.AddWithValue("@value", value);
        cmd.Parameters.AddWithValue("@expiresAt", expiresAt.HasValue ? expiresAt.Value.ToString("O") : DBNull.Value);
        await cmd.ExecuteNonQueryAsync(token);

        _logger.LogDebug("L2 cache write for {CacheKey} ({Bytes} bytes, expires {ExpiresAt})", key, value.Length, expiresAt?.ToString("O") ?? "never");

        PurgeIfNeeded();
    }

    public void Remove(string key)
    {
        using var connection = CreateConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "DELETE FROM CacheEntries WHERE Key = @key";
        cmd.Parameters.AddWithValue("@key", key);
        cmd.ExecuteNonQuery();

        _logger.LogDebug("L2 cache remove for {CacheKey}", key);
    }

    public async Task RemoveAsync(string key, CancellationToken token = default)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(token);
        await using var pragmaCmd = connection.CreateCommand();
        pragmaCmd.CommandText = "PRAGMA busy_timeout = 5000;";
        await pragmaCmd.ExecuteNonQueryAsync(token);

        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "DELETE FROM CacheEntries WHERE Key = @key";
        cmd.Parameters.AddWithValue("@key", key);
        await cmd.ExecuteNonQueryAsync(token);

        _logger.LogDebug("L2 cache remove for {CacheKey}", key);
    }

    public void Refresh(string key) { }

    public Task RefreshAsync(string key, CancellationToken token = default) => Task.CompletedTask;

    private static DateTime? ComputeExpiration(DistributedCacheEntryOptions options)
    {
        if (options.AbsoluteExpiration.HasValue)
            return options.AbsoluteExpiration.Value.UtcDateTime;

        if (options.AbsoluteExpirationRelativeToNow.HasValue)
            return DateTime.UtcNow + options.AbsoluteExpirationRelativeToNow.Value;

        if (options.SlidingExpiration.HasValue)
            return DateTime.UtcNow + options.SlidingExpiration.Value;

        return null;
    }

    private void PurgeIfNeeded()
    {
        if (Interlocked.Increment(ref _writeCount) % PurgeInterval != 0) return;

        using var connection = CreateConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "DELETE FROM CacheEntries WHERE ExpiresAtUtc IS NOT NULL AND ExpiresAtUtc < @now";
        cmd.Parameters.AddWithValue("@now", DateTime.UtcNow.ToString("O"));
        var purged = cmd.ExecuteNonQuery();

        if (purged > 0)
            _logger.LogDebug("L2 cache purged {Count} expired entries", purged);
    }

    public void Dispose()
    {
    }
}
