using System.Diagnostics;
using Dapper;
using EveOnline.Industry.Domain.Aggregates.MarketHistory;
using EveOnline.Industry.Domain.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EveOnline.Industry.Infrastructure.Local.Persistance;

public class MarketHistoryRepository : IMarketHistoryRepository
{
    private readonly LocalDbContext _dbContext;
    private readonly string _readConnectionString;
    private readonly ILogger<MarketHistoryRepository> _logger;

    public MarketHistoryRepository(LocalDbContext dbContext, LocalDbConnectionString connectionString, ILogger<MarketHistoryRepository> logger)
    {
        _dbContext = dbContext;
        _readConnectionString = connectionString.Value;
        _logger = logger;
    }

    /// <summary>
    /// Upserts market history entries for a (region, type) pair.
    /// Inserts new entries and updates existing ones (same region + type + date).
    /// </summary>
    public async Task UpsertHistoryAsync(long regionId, long typeId, IEnumerable<MarketHistoryEntry> entries)
    {
        using var span = InfraObservability.Tracer.StartActivity("db.market_history.upsert", ActivityKind.Internal);
        span?.SetTag("region.id", regionId);
        span?.SetTag("type.id", typeId);
        _logger.LogDebug("Upserting history for region {RegionId} type {TypeId}", regionId, typeId);

        var connection = (SqliteConnection)_dbContext.Database.GetDbConnection();
        await connection.OpenAsync();

        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync();

        using var cmd = connection.CreateCommand();
        cmd.Transaction = transaction;
        cmd.CommandText = """
            INSERT INTO market_history (RegionId, TypeId, EntryDate, Average, Highest, Lowest, OrderCount, Volume, FetchedAt)
            VALUES (@regionId, @typeId, @entryDate, @average, @highest, @lowest, @orderCount, @volume, @fetchedAt)
            ON CONFLICT(RegionId, TypeId, EntryDate) DO UPDATE SET
                Average = excluded.Average,
                Highest = excluded.Highest,
                Lowest = excluded.Lowest,
                OrderCount = excluded.OrderCount,
                Volume = excluded.Volume,
                FetchedAt = excluded.FetchedAt
            """;

        var pRegionId = cmd.Parameters.Add("@regionId", SqliteType.Integer);
        var pTypeId = cmd.Parameters.Add("@typeId", SqliteType.Integer);
        var pEntryDate = cmd.Parameters.Add("@entryDate", SqliteType.Text);
        var pAverage = cmd.Parameters.Add("@average", SqliteType.Real);
        var pHighest = cmd.Parameters.Add("@highest", SqliteType.Real);
        var pLowest = cmd.Parameters.Add("@lowest", SqliteType.Real);
        var pOrderCount = cmd.Parameters.Add("@orderCount", SqliteType.Integer);
        var pVolume = cmd.Parameters.Add("@volume", SqliteType.Integer);
        var pFetchedAt = cmd.Parameters.Add("@fetchedAt", SqliteType.Text);
        cmd.Prepare();

        var now = DateTimeOffset.UtcNow.ToString("O");

        foreach (var entry in entries)
        {
            pRegionId.Value = regionId;
            pTypeId.Value = typeId;
            pEntryDate.Value = entry.EntryDate;
            pAverage.Value = entry.Average;
            pHighest.Value = entry.Highest;
            pLowest.Value = entry.Lowest;
            pOrderCount.Value = entry.OrderCount;
            pVolume.Value = entry.Volume;
            pFetchedAt.Value = now;
            await cmd.ExecuteNonQueryAsync();
        }

        await transaction.CommitAsync();
    }

    /// <summary>
    /// Returns the most recent FetchedAt timestamp for a (region, type) pair,
    /// or null if no history exists.
    /// </summary>
    public async Task<DateTimeOffset?> GetLatestFetchTimeAsync(long regionId, long typeId)
    {
        using var span = InfraObservability.Tracer.StartActivity("db.market_history.get_latest_fetch_time", ActivityKind.Internal);
        span?.SetTag("region.id", regionId);
        span?.SetTag("type.id", typeId);
        _logger.LogDebug("Getting latest fetch time for region {RegionId} type {TypeId}", regionId, typeId);

        using var connection = new SqliteConnection(_readConnectionString);
        await connection.OpenAsync();
        SqlitePragmas.ApplyLocalDbPragmas(connection);

        var result = await connection.QuerySingleOrDefaultAsync<string?>(
            "SELECT MAX(FetchedAt) FROM market_history WHERE RegionId = @regionId AND TypeId = @typeId",
            new { regionId, typeId });

        return result is not null && DateTimeOffset.TryParse(result, out var dto) ? dto : null;
    }

    /// <summary>
    /// Returns the average daily volume for a set of types in a region over the last N days.
    /// Returns a dictionary of TypeId → average daily volume.
    /// </summary>
    public async Task<Dictionary<long, double>> GetAverageDailyVolumeAsync(
        long regionId, IReadOnlyList<long> typeIds, int days = 30)
    {
        if (typeIds.Count == 0) return new();

        using var span = InfraObservability.Tracer.StartActivity("db.market_history.get_avg_daily_volume", ActivityKind.Internal);
        span?.SetTag("region.id", regionId);
        span?.SetTag("type.count", typeIds.Count);
        _logger.LogDebug("Getting average daily volume for {TypeCount} types in region {RegionId}", typeIds.Count, regionId);

        using var connection = new SqliteConnection(_readConnectionString);
        await connection.OpenAsync();
        SqlitePragmas.ApplyLocalDbPragmas(connection);

        var cutoffDate = DateTimeOffset.UtcNow.AddDays(-days).ToString("yyyy-MM-dd");

        var parameters = new DynamicParameters();
        parameters.Add("regionId", regionId);
        parameters.Add("cutoffDate", cutoffDate);

        var paramNames = new List<string>(typeIds.Count);
        for (var i = 0; i < typeIds.Count; i++)
        {
            var paramName = $"t{i}";
            paramNames.Add($"@{paramName}");
            parameters.Add(paramName, typeIds[i]);
        }

        var sql = $"""
            SELECT TypeId, AVG(CAST(Volume AS REAL)) AS AvgVolume
            FROM market_history
            WHERE RegionId = @regionId
              AND TypeId IN ({string.Join(',', paramNames)})
              AND EntryDate >= @cutoffDate
            GROUP BY TypeId
            """;

        var rows = await connection.QueryAsync<(long TypeId, double AvgVolume)>(sql, parameters);
        return rows.ToDictionary(r => r.TypeId, r => r.AvgVolume);
    }

    /// <summary>
    /// Returns type IDs from the given list that have stale or missing history data.
    /// A type is considered stale if its latest FetchedAt is older than the staleness threshold.
    /// </summary>
    public async Task<List<long>> GetStaleTypeIdsAsync(
        long regionId, IReadOnlyList<long> typeIds, TimeSpan stalenessThreshold)
    {
        if (typeIds.Count == 0) return [];

        using var span = InfraObservability.Tracer.StartActivity("db.market_history.get_stale_types", ActivityKind.Internal);
        span?.SetTag("region.id", regionId);
        span?.SetTag("type.count", typeIds.Count);
        _logger.LogDebug("Checking stale types for {TypeCount} types in region {RegionId}", typeIds.Count, regionId);

        using var connection = new SqliteConnection(_readConnectionString);
        await connection.OpenAsync();
        SqlitePragmas.ApplyLocalDbPragmas(connection);

        var cutoff = DateTimeOffset.UtcNow.Subtract(stalenessThreshold).ToString("O");

        var parameters = new DynamicParameters();
        parameters.Add("regionId", regionId);
        parameters.Add("cutoff", cutoff);

        var paramNames = new List<string>(typeIds.Count);
        for (var i = 0; i < typeIds.Count; i++)
        {
            var paramName = $"t{i}";
            paramNames.Add($"@{paramName}");
            parameters.Add(paramName, typeIds[i]);
        }

        // Find types that have fresh data
        var sql = $"""
            SELECT DISTINCT TypeId
            FROM market_history
            WHERE RegionId = @regionId
              AND TypeId IN ({string.Join(',', paramNames)})
              AND FetchedAt >= @cutoff
            """;

        var freshTypes = (await connection.QueryAsync<long>(sql, parameters)).ToHashSet();

        // Return types not in the fresh set
        return typeIds.Where(id => !freshTypes.Contains(id)).ToList();
    }

    /// <summary>
    /// Returns the raw market history entries for a specific (region, type) pair
    /// over the last N days, ordered by date ascending.
    /// </summary>
    public async Task<List<MarketHistoryEntry>> GetHistoryForTypeAsync(long regionId, long typeId, int days = 90)
    {
        using var span = InfraObservability.Tracer.StartActivity("db.market_history.get_for_type", ActivityKind.Internal);
        span?.SetTag("region.id", regionId);
        span?.SetTag("type.id", typeId);
        span?.SetTag("days", days);
        _logger.LogDebug("Getting history for type {TypeId} in region {RegionId} over {Days} days", typeId, regionId, days);

        using var connection = new SqliteConnection(_readConnectionString);
        await connection.OpenAsync();
        SqlitePragmas.ApplyLocalDbPragmas(connection);

        var cutoffDate = DateTimeOffset.UtcNow.AddDays(-days).ToString("yyyy-MM-dd");

        var sql = """
            SELECT Id, RegionId, TypeId, EntryDate, Average, Highest, Lowest, OrderCount, Volume, FetchedAt
            FROM market_history
            WHERE RegionId = @regionId
              AND TypeId = @typeId
              AND EntryDate >= @cutoffDate
            ORDER BY EntryDate ASC
            """;

        var rows = await connection.QueryAsync<MarketHistoryEntry>(sql, new { regionId, typeId, cutoffDate });
        return rows.ToList();
    }
}
