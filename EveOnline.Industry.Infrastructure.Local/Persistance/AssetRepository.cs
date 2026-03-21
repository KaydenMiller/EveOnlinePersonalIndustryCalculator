using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using EveOnline.Core.Ids;
using EveOnline.Industry.Domain.Aggregates.Asset;
using EveOnline.Industry.Domain.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using NodaTime;
using NodaTime.Text;

namespace EveOnline.Industry.Infrastructure.Local.Persistance;

public class AssetRepository : IAssetRepository
{
    private static readonly InstantPattern SqliteInstantPattern =
        InstantPattern.CreateWithInvariantCulture("uuuu'-'MM'-'dd' 'HH':'mm':'ss'.'FFFFFFFFF");

    private static string FormatInstant(Instant instant) => SqliteInstantPattern.Format(instant);

    private static Instant ParseInstant(string s) => SqliteInstantPattern.Parse(s).Value;

    private readonly string _connectionString;
    private readonly ILogger<AssetRepository> _logger;

    public AssetRepository(LocalDbConnectionString connectionString, ILogger<AssetRepository> logger)
    {
        _connectionString = connectionString.Value;
        _logger = logger;
    }

    public async Task<List<CharacterAsset>> GetAssetsAsync(CharacterId characterId)
    {
        using var span = InfraObservability.Tracer.StartActivity("db.asset.get_all", ActivityKind.Internal);
        span?.SetTag("character.id", characterId.Value);
        _logger.LogDebug("Getting assets for character {CharacterId}", characterId.Value);

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var rows = await connection.QueryAsync<AssetRow>(
            "SELECT * FROM character_assets WHERE character_id = @CharacterId ORDER BY type_name ASC",
            new { CharacterId = (long)characterId });

        return rows.Select(MapFromRow).ToList();
    }

    public async Task<List<CharacterAsset>> GetAssetsAtLocationAsync(CharacterId characterId, long locationId)
    {
        using var span = InfraObservability.Tracer.StartActivity("db.asset.get_at_location", ActivityKind.Internal);
        span?.SetTag("character.id", characterId.Value);
        span?.SetTag("location.id", locationId);
        _logger.LogDebug("Getting assets at location {LocationId} for character {CharacterId}", locationId, characterId.Value);

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var rows = await connection.QueryAsync<AssetRow>(
            "SELECT * FROM character_assets WHERE character_id = @CharacterId AND location_id = @LocationId ORDER BY type_name ASC",
            new { CharacterId = (long)characterId, LocationId = locationId });

        return rows.Select(MapFromRow).ToList();
    }

    public async Task<Dictionary<int, long>> GetMaterialQuantitiesAsync(CharacterId characterId)
    {
        using var span = InfraObservability.Tracer.StartActivity("db.asset.get_material_quantities", ActivityKind.Internal);
        span?.SetTag("character.id", characterId.Value);
        _logger.LogDebug("Getting material quantities for character {CharacterId}", characterId.Value);

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var rows = await connection.QueryAsync<(int type_id, long quantity)>(
            """
            SELECT type_id, SUM(quantity) AS quantity
            FROM character_assets
            WHERE character_id = @CharacterId AND is_singleton = 0
            GROUP BY type_id
            """,
            new { CharacterId = (long)characterId });

        return rows.ToDictionary(r => r.type_id, r => r.quantity);
    }

    public async Task<long> GetQuantityOfTypeAsync(CharacterId characterId, int typeId)
    {
        using var span = InfraObservability.Tracer.StartActivity("db.asset.get_quantity_of_type", ActivityKind.Internal);
        span?.SetTag("character.id", characterId.Value);
        span?.SetTag("type.id", typeId);
        _logger.LogDebug("Getting quantity of type {TypeId} for character {CharacterId}", typeId, characterId.Value);

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var result = await connection.ExecuteScalarAsync<long?>(
            """
            SELECT SUM(quantity)
            FROM character_assets
            WHERE character_id = @CharacterId AND type_id = @TypeId AND is_singleton = 0
            """,
            new { CharacterId = (long)characterId, TypeId = typeId });

        return result ?? 0L;
    }

    public async Task UpsertAssetsAsync(CharacterId characterId, List<CharacterAsset> assets)
    {
        using var span = InfraObservability.Tracer.StartActivity("db.asset.upsert", ActivityKind.Internal);
        span?.SetTag("character.id", characterId.Value);
        span?.SetTag("asset.count", assets.Count);
        _logger.LogInformation("Upserting {AssetCount} assets for character {CharacterId}", assets.Count, characterId.Value);

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        await connection.ExecuteAsync(
            "DELETE FROM character_assets WHERE character_id = @CharacterId",
            new { CharacterId = (long)characterId }, transaction);

        if (assets.Count > 0)
        {
            const string sql = """
                INSERT INTO character_assets (
                    item_id, character_id, type_id, location_id, location_flag,
                    location_type, quantity, is_singleton, type_name, location_name,
                    volume, synced_at
                ) VALUES (
                    @ItemId, @CharacterId, @TypeId, @LocationId, @LocationFlag,
                    @LocationType, @Quantity, @IsSingleton, @TypeName, @LocationName,
                    @Volume, @SyncedAt
                )
                """;

            foreach (var asset in assets)
            {
                await connection.ExecuteAsync(sql, new
                {
                    asset.ItemId,
                    CharacterId = (long)asset.CharacterId,
                    asset.TypeId,
                    asset.LocationId,
                    asset.LocationFlag,
                    asset.LocationType,
                    asset.Quantity,
                    asset.IsSingleton,
                    asset.TypeName,
                    asset.LocationName,
                    asset.Volume,
                    SyncedAt = FormatInstant(asset.SyncedAt)
                }, transaction);
            }
        }

        await transaction.CommitAsync();
    }

    public async Task<List<AssetLocationSummaryDto>> GetLocationSummariesAsync(CharacterId characterId)
    {
        using var span = InfraObservability.Tracer.StartActivity("db.asset.get_location_summaries", ActivityKind.Internal);
        span?.SetTag("character.id", characterId.Value);
        _logger.LogDebug("Getting location summaries for character {CharacterId}", characterId.Value);

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var rows = await connection.QueryAsync<AssetLocationSummaryDto>(
            """
            SELECT
                location_id AS LocationId,
                MAX(location_name) AS LocationName,
                MAX(location_type) AS LocationType,
                COUNT(*) AS ItemCount,
                COUNT(DISTINCT type_id) AS UniqueTypeCount
            FROM character_assets
            WHERE character_id = @CharacterId
            GROUP BY location_id
            ORDER BY MAX(location_name) ASC
            """,
            new { CharacterId = (long)characterId });

        return rows.ToList();
    }

    public async Task<Instant?> GetLatestSyncTimeAsync(CharacterId characterId)
    {
        using var span = InfraObservability.Tracer.StartActivity("db.asset.get_latest_sync_time", ActivityKind.Internal);
        span?.SetTag("character.id", characterId.Value);
        _logger.LogDebug("Getting latest sync time for character {CharacterId}", characterId.Value);

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var result = await connection.ExecuteScalarAsync<string?>(
            "SELECT MAX(synced_at) FROM character_assets WHERE character_id = @CharacterId",
            new { CharacterId = (long)characterId });

        return result is not null ? ParseInstant(result) : null;
    }

    private static CharacterAsset MapFromRow(AssetRow row)
    {
        return new CharacterAsset(row.item_id)
        {
            ItemId = row.item_id,
            CharacterId = (CharacterId)row.character_id,
            TypeId = row.type_id,
            LocationId = row.location_id,
            LocationFlag = row.location_flag ?? "",
            LocationType = row.location_type ?? "",
            Quantity = row.quantity,
            IsSingleton = row.is_singleton,
            TypeName = row.type_name ?? "",
            LocationName = row.location_name,
            Volume = row.volume,
            SyncedAt = ParseInstant(row.synced_at)
        };
    }

    // Dapper row DTO — property names match SQL column names exactly
    private class AssetRow
    {
        public long item_id { get; set; }
        public long character_id { get; set; }
        public int type_id { get; set; }
        public long location_id { get; set; }
        public string? location_flag { get; set; }
        public string? location_type { get; set; }
        public int quantity { get; set; }
        public bool is_singleton { get; set; }
        public string? type_name { get; set; }
        public string? location_name { get; set; }
        public double? volume { get; set; }
        public string synced_at { get; set; } = "";
    }
}
