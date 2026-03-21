using System;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using EveOnline.Industry.Infrastructure.Local;
using EveOnline.Industry.StaticData.Infrastructure;
using ICSharpCode.SharpZipLib.BZip2;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EveOnline.Industry.Services;

public record SdeDatabasePath(string Value);

public record SdeUpdateCheckResult(bool IsUpdateAvailable, string RemoteMd5);

public class SdeUpdateService
{
    private const string BaseUrl = "https://www.fuzzwork.co.uk/dump/";
    private const string BzipFileName = "sqlite-latest.sqlite.bz2";
    private const string Md5FileName = "sqlite-latest.sqlite.bz2.md5";

    private readonly UserPreferencesService _preferences;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly EveOnlineDbContext _sdeContext;
    private readonly ILogger<SdeUpdateService> _logger;
    private readonly string _sdePath;

    public SdeUpdateService(
        UserPreferencesService preferences,
        IHttpClientFactory httpClientFactory,
        EveOnlineDbContext sdeContext,
        ILogger<SdeUpdateService> logger,
        SdeDatabasePath sdePath)
    {
        _preferences = preferences;
        _httpClientFactory = httpClientFactory;
        _sdeContext = sdeContext;
        _logger = logger;
        _sdePath = sdePath.Value;
    }

    public async Task<SdeUpdateCheckResult> CheckForUpdateAsync(CancellationToken ct = default)
    {
        var client = _httpClientFactory.CreateClient("sde");
        var md5Text = await client.GetStringAsync(BaseUrl + Md5FileName, ct);

        // MD5 files are typically "hash  filename" or just "hash"
        var remoteMd5 = md5Text.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries)[0].ToLowerInvariant();
        var storedMd5 = _preferences.Preferences.SdeMd5Hash;

        var isUpdateAvailable = !string.Equals(remoteMd5, storedMd5, StringComparison.OrdinalIgnoreCase);

        _logger.LogInformation("SDE update check: remote={RemoteMd5}, stored={StoredMd5}, updateAvailable={Available}",
            remoteMd5, storedMd5 ?? "(none)", isUpdateAvailable);

        return new SdeUpdateCheckResult(isUpdateAvailable, remoteMd5);
    }

    public async Task UpdateAsync(IProgress<(double percent, string status)>? progress, CancellationToken ct = default)
    {
        progress?.Report((0, "Checking for updates..."));
        var check = await CheckForUpdateAsync(ct);

        if (!check.IsUpdateAvailable)
        {
            progress?.Report((100, "SDE is already up to date."));
            return;
        }

        var tempBz2 = Path.GetTempFileName();
        var tempSqlite = Path.GetTempFileName();

        try
        {
            // 1. Download .bz2 archive
            await DownloadAsync(tempBz2, progress, ct);

            // 2. Verify downloaded file MD5 matches remote hash
            progress?.Report((65, "Verifying download..."));
            var downloadedMd5 = await ComputeMd5Async(tempBz2, ct);

            if (!string.Equals(downloadedMd5, check.RemoteMd5, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"MD5 mismatch: expected {check.RemoteMd5}, got {downloadedMd5}. Download may be corrupted.");
            }

            // 3. Decompress BZ2 → SQLite
            progress?.Report((70, "Decompressing..."));
            await Task.Run(() =>
            {
                using var inStream = File.OpenRead(tempBz2);
                using var outStream = File.Create(tempSqlite);
                BZip2.Decompress(inStream, outStream, false);
            }, ct);

            // 4. Close SDE DB connection
            progress?.Report((90, "Replacing SDE database..."));
            var connection = (SqliteConnection)_sdeContext.Database.GetDbConnection();

            // Disable query_only so we can close cleanly, then close
            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText = "PRAGMA query_only = OFF;";
                cmd.ExecuteNonQuery();
            }

            connection.Close();

            // Clear SQLite connection pool to release file locks
            SqliteConnection.ClearAllPools();

            // 5. Replace the SDE file
            _logger.LogInformation("Replacing SDE file at {Path}", _sdePath);
            File.Copy(tempSqlite, _sdePath, overwrite: true);

            // 6. Reopen connection and reapply read-only PRAGMAs
            connection.Open();
            SqlitePragmas.ApplySdeReadOnlyPragmas(connection);

            // 7. Save MD5 to preferences
            _preferences.Preferences.SdeMd5Hash = check.RemoteMd5;
            _preferences.Save();

            _logger.LogInformation("SDE updated successfully. New MD5: {Md5}", check.RemoteMd5);
            progress?.Report((100, "SDE updated successfully."));
        }
        finally
        {
            // Clean up temp files
            TryDeleteFile(tempBz2);
            TryDeleteFile(tempSqlite);
        }
    }

    private async Task DownloadAsync(string destinationPath, IProgress<(double percent, string status)>? progress, CancellationToken ct)
    {
        var client = _httpClientFactory.CreateClient("sde");

        using var response = await client.GetAsync(BaseUrl + BzipFileName, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();

        var totalBytes = response.Content.Headers.ContentLength;

        await using var contentStream = await response.Content.ReadAsStreamAsync(ct);
        await using var fileStream = File.Create(destinationPath);

        var buffer = new byte[81920];
        long totalRead = 0;
        int bytesRead;

        while ((bytesRead = await contentStream.ReadAsync(buffer, ct)) > 0)
        {
            await fileStream.WriteAsync(buffer.AsMemory(0, bytesRead), ct);
            totalRead += bytesRead;

            if (totalBytes is > 0)
            {
                var downloadPercent = (double)totalRead / totalBytes.Value * 60; // 5-65% range
                var mb = totalRead / (1024.0 * 1024.0);
                var totalMb = totalBytes.Value / (1024.0 * 1024.0);
                progress?.Report((5 + downloadPercent, $"Downloading... {mb:F1} / {totalMb:F1} MB"));
            }
        }
    }

    private static async Task<string> ComputeMd5Async(string filePath, CancellationToken ct)
    {
        return await Task.Run(() =>
        {
            using var md5 = MD5.Create();
            using var stream = File.OpenRead(filePath);
            var hash = md5.ComputeHash(stream);
            return Convert.ToHexStringLower(hash);
        }, ct);
    }

    private void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to delete temp file {Path}", path);
        }
    }
}
