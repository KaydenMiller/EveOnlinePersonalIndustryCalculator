using System.Diagnostics;
using System.Text;
using Dapper;
using EveOnline.Core.Ids;
using EveOnline.Industry.Domain.Aggregates.Market;
using EveOnline.Industry.Domain.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NodaTime;
using NodaTime.Text;

namespace EveOnline.Industry.Infrastructure.Local.Persistance;

public class StructureMarketRepository : IStructureMarketRepository
{
    // Must match the pattern used by EntityFrameworkCore.Sqlite.NodaTime
    private static readonly InstantPattern SqliteInstantPattern =
        InstantPattern.CreateWithInvariantCulture("uuuu'-'MM'-'dd' 'HH':'mm':'ss'.'FFFFFFFFF");

    private static string FormatInstant(Instant instant) => SqliteInstantPattern.Format(instant);

    private readonly LocalDbContext _dbContext;
    private readonly string _readConnectionString;
    private readonly ILogger<StructureMarketRepository> _logger;

    public StructureMarketRepository(LocalDbContext dbContext, LocalDbConnectionString connectionString, ILogger<StructureMarketRepository> logger)
    {
        _dbContext = dbContext;
        _readConnectionString = connectionString.Value;
        _logger = logger;
    }

    public async Task<StructureMarket?> GetByStructureId(StructureId structureId)
    {
        using var span = InfraObservability.Tracer.StartActivity("db.structure_market.get", ActivityKind.Internal);
        span?.SetTag("structure.id", structureId.Value);
        _logger.LogDebug("Getting structure market for {StructureId}", structureId.Value);

        return await _dbContext.StructureMarkets
            .AsNoTracking()
            .Include(m => m.Items)
            .ThenInclude(i => i.Orders)
            .SingleOrDefaultAsync(m => m.Id == structureId);
    }

    public async Task<List<StructureMarket>> GetAll()
    {
        using var span = InfraObservability.Tracer.StartActivity("db.structure_market.get_all", ActivityKind.Internal);
        _logger.LogDebug("Getting all structure markets");

        return await _dbContext.StructureMarkets
            .AsNoTracking()
            .Include(m => m.Items)
            .ThenInclude(i => i.Orders)
            .ToListAsync();
    }

    public async Task<bool> HasData(StructureId structureId)
    {
        using var span = InfraObservability.Tracer.StartActivity("db.structure_market.has_data", ActivityKind.Internal);
        span?.SetTag("structure.id", structureId.Value);
        _logger.LogDebug("Checking data existence for {StructureId}", structureId.Value);

        return await _dbContext.StructureMarkets
            .AsNoTracking()
            .AnyAsync(m => m.Id == structureId);
    }

    public async Task<DateTimeOffset?> GetLatestSyncTimeAsync()
    {
        using var span = InfraObservability.Tracer.StartActivity("db.structure_market.get_latest_sync_time", ActivityKind.Internal);
        _logger.LogDebug("Getting latest sync time");

        var latest = await _dbContext.StructureMarkets
            .AsNoTracking()
            .OrderByDescending(m => m.SyncedAt)
            .FirstOrDefaultAsync();

        return latest?.SyncedAt.ToDateTimeOffset();
    }

    public async Task<List<MarketComparisonDto>> CompareStructuresAsync(
        long sourceStructureId,
        long destStructureId,
        string sourceCol = "s.MinSellPrice",
        string destCol = "d.MinSellPrice",
        double? minSellPrice = null,
        double? maxSellPrice = null,
        long? minSellVolume = null,
        long? maxSellVolume = null,
        long? minDestSellVolume = null,
        long? maxDestSellVolume = null,
        double? minMargin = null,
        double? maxMargin = null,
        double? minMarginPercent = null,
        double? maxMarginPercent = null,
        double? minVolume = null,
        double? maxVolume = null,
        IReadOnlyList<long>? excludedTypeIds = null,
        int maxResults = 500)
    {
        using var span = InfraObservability.Tracer.StartActivity("db.structure_market.compare", ActivityKind.Internal);
        span?.SetTag("source_structure.id", sourceStructureId);
        span?.SetTag("dest_structure.id", destStructureId);
        _logger.LogInformation("Comparing structures {SourceId} vs {DestId}", sourceStructureId, destStructureId);

        using var connection = new SqliteConnection(_readConnectionString);
        await connection.OpenAsync();
        SqlitePragmas.ApplyLocalDbPragmas(connection);

        var sql = new StringBuilder($"""
            WITH source_agg AS (
                SELECT mi.TypeId, mi.TypeName, mi.category_path, mi.Volume,
                    MIN(CASE WHEN o.IsBuyOrder = 0 THEN o.Price END) AS MinSellPrice,
                    MAX(CASE WHEN o.IsBuyOrder = 0 THEN o.Price END) AS MaxSellPrice,
                    MIN(CASE WHEN o.IsBuyOrder = 1 THEN o.Price END) AS MinBuyPrice,
                    MAX(CASE WHEN o.IsBuyOrder = 1 THEN o.Price END) AS MaxBuyPrice,
                    COALESCE(SUM(CASE WHEN o.IsBuyOrder = 0 THEN o.VolumeRemaining END), 0) AS SellVolume,
                    COALESCE(SUM(CASE WHEN o.IsBuyOrder = 1 THEN o.VolumeRemaining END), 0) AS BuyVolume
                FROM market_items mi
                INNER JOIN order_infos o ON o.MarketItemId = mi.Id
                WHERE mi.StructureId = @sourceId
                GROUP BY mi.TypeId, mi.TypeName, mi.category_path, mi.Volume
            ),
            dest_agg AS (
                SELECT mi.TypeId, mi.TypeName, mi.category_path,
                    MIN(CASE WHEN o.IsBuyOrder = 0 THEN o.Price END) AS MinSellPrice,
                    MAX(CASE WHEN o.IsBuyOrder = 0 THEN o.Price END) AS MaxSellPrice,
                    MIN(CASE WHEN o.IsBuyOrder = 1 THEN o.Price END) AS MinBuyPrice,
                    MAX(CASE WHEN o.IsBuyOrder = 1 THEN o.Price END) AS MaxBuyPrice,
                    COALESCE(SUM(CASE WHEN o.IsBuyOrder = 0 THEN o.VolumeRemaining END), 0) AS SellVolume,
                    COALESCE(SUM(CASE WHEN o.IsBuyOrder = 1 THEN o.VolumeRemaining END), 0) AS BuyVolume
                FROM market_items mi
                INNER JOIN order_infos o ON o.MarketItemId = mi.Id
                WHERE mi.StructureId = @destId
                GROUP BY mi.TypeId, mi.TypeName, mi.category_path
            )
            SELECT s.TypeId, s.TypeName, s.category_path AS CategoryPath, s.Volume,
                s.MinSellPrice AS SourceMinSell, s.MaxSellPrice AS SourceMaxSell,
                s.MinBuyPrice AS SourceMinBuy, s.MaxBuyPrice AS SourceMaxBuy,
                s.SellVolume AS SourceSellVolume, s.BuyVolume AS SourceBuyVolume,
                d.MinSellPrice AS DestMinSell, d.MaxSellPrice AS DestMaxSell,
                d.MinBuyPrice AS DestMinBuy, d.MaxBuyPrice AS DestMaxBuy,
                d.SellVolume AS DestSellVolume, d.BuyVolume AS DestBuyVolume,
                ({destCol} - {sourceCol}) AS Margin,
                CASE WHEN {sourceCol} > 0
                    THEN ({destCol} - {sourceCol}) / {sourceCol} * 100.0
                    ELSE NULL END AS MarginPercent
            FROM source_agg s
            INNER JOIN dest_agg d ON s.TypeId = d.TypeId
            WHERE 1=1
            """);

        var parameters = new DynamicParameters();
        parameters.Add("sourceId", sourceStructureId);
        parameters.Add("destId", destStructureId);

        if (minSellPrice.HasValue)
        {
            sql.Append($" AND {sourceCol} >= @minSellPrice");
            parameters.Add("minSellPrice", minSellPrice.Value);
        }
        if (maxSellPrice.HasValue)
        {
            sql.Append($" AND {sourceCol} <= @maxSellPrice");
            parameters.Add("maxSellPrice", maxSellPrice.Value);
        }
        if (minSellVolume.HasValue)
        {
            sql.Append(" AND s.SellVolume >= @minSellVolume");
            parameters.Add("minSellVolume", minSellVolume.Value);
        }
        if (maxSellVolume.HasValue)
        {
            sql.Append(" AND s.SellVolume <= @maxSellVolume");
            parameters.Add("maxSellVolume", maxSellVolume.Value);
        }
        if (minDestSellVolume.HasValue)
        {
            sql.Append(" AND d.SellVolume >= @minDestSellVolume");
            parameters.Add("minDestSellVolume", minDestSellVolume.Value);
        }
        if (maxDestSellVolume.HasValue)
        {
            sql.Append(" AND d.SellVolume <= @maxDestSellVolume");
            parameters.Add("maxDestSellVolume", maxDestSellVolume.Value);
        }
        if (minMargin.HasValue)
        {
            sql.Append($" AND ({destCol} - {sourceCol}) >= @minMargin");
            parameters.Add("minMargin", minMargin.Value);
        }
        if (maxMargin.HasValue)
        {
            sql.Append($" AND ({destCol} - {sourceCol}) <= @maxMargin");
            parameters.Add("maxMargin", maxMargin.Value);
        }
        if (minMarginPercent.HasValue)
        {
            sql.Append($" AND CASE WHEN {sourceCol} > 0 THEN ({destCol} - {sourceCol}) / {sourceCol} * 100.0 ELSE NULL END >= @minMarginPct");
            parameters.Add("minMarginPct", minMarginPercent.Value);
        }
        if (maxMarginPercent.HasValue)
        {
            sql.Append($" AND CASE WHEN {sourceCol} > 0 THEN ({destCol} - {sourceCol}) / {sourceCol} * 100.0 ELSE NULL END <= @maxMarginPct");
            parameters.Add("maxMarginPct", maxMarginPercent.Value);
        }
        if (minVolume.HasValue)
        {
            sql.Append(" AND s.Volume >= @minVolume");
            parameters.Add("minVolume", minVolume.Value);
        }
        if (maxVolume.HasValue)
        {
            sql.Append(" AND s.Volume <= @maxVolume");
            parameters.Add("maxVolume", maxVolume.Value);
        }
        if (excludedTypeIds is { Count: > 0 })
        {
            var paramNames = new List<string>(excludedTypeIds.Count);
            for (var i = 0; i < excludedTypeIds.Count; i++)
            {
                var paramName = $"ex{i}";
                paramNames.Add($"@{paramName}");
                parameters.Add(paramName, excludedTypeIds[i]);
            }
            sql.Append($" AND s.TypeId NOT IN ({string.Join(',', paramNames)})");
        }

        sql.Append(" ORDER BY Margin DESC");
        sql.Append(" LIMIT @maxResults");
        parameters.Add("maxResults", maxResults);

        var results = await connection.QueryAsync<MarketComparisonDto>(sql.ToString(), parameters);
        return results.AsList();
    }

    public async Task<List<MarketItemSummaryDto>> GetItemSummariesAsync(StructureId structureId)
    {
        using var span = InfraObservability.Tracer.StartActivity("db.structure_market.get_item_summaries", ActivityKind.Internal);
        span?.SetTag("structure.id", structureId.Value);
        _logger.LogDebug("Getting item summaries for {StructureId}", structureId.Value);

        using var connection = new SqliteConnection(_readConnectionString);
        await connection.OpenAsync();
        SqlitePragmas.ApplyLocalDbPragmas(connection);

        const string sql = """
            SELECT mi.TypeId, mi.TypeName, mi.category_path AS CategoryPath, mi.Volume,
                MIN(CASE WHEN o.IsBuyOrder = 0 THEN o.Price END) AS BestSellPrice,
                MAX(CASE WHEN o.IsBuyOrder = 1 THEN o.Price END) AS BestBuyPrice,
                COALESCE(SUM(CASE WHEN o.IsBuyOrder = 0 THEN o.VolumeRemaining END), 0) AS TotalSellVolume,
                COALESCE(SUM(CASE WHEN o.IsBuyOrder = 1 THEN o.VolumeRemaining END), 0) AS TotalBuyVolume,
                COALESCE(SUM(CASE WHEN o.IsBuyOrder = 0 THEN 1 END), 0) AS SellOrderCount,
                COALESCE(SUM(CASE WHEN o.IsBuyOrder = 1 THEN 1 END), 0) AS BuyOrderCount
            FROM market_items mi
            INNER JOIN order_infos o ON o.MarketItemId = mi.Id
            WHERE mi.StructureId = @structureId
            GROUP BY mi.TypeId, mi.TypeName, mi.category_path, mi.Volume
            ORDER BY mi.TypeName
            """;

        var results = await connection.QueryAsync<MarketItemSummaryDto>(sql, new { structureId = structureId.Value });
        return results.AsList();
    }

    public async Task<List<OrderDetailDto>> GetOrdersForTypeAsync(StructureId structureId, long typeId)
    {
        using var span = InfraObservability.Tracer.StartActivity("db.structure_market.get_orders_for_type", ActivityKind.Internal);
        span?.SetTag("structure.id", structureId.Value);
        span?.SetTag("type.id", typeId);
        _logger.LogDebug("Getting orders for type {TypeId} in {StructureId}", typeId, structureId.Value);

        using var connection = new SqliteConnection(_readConnectionString);
        await connection.OpenAsync();
        SqlitePragmas.ApplyLocalDbPragmas(connection);

        const string sql = """
            SELECT o.Id AS OrderId, o.IsBuyOrder, o.Price, o.VolumeRemaining, o.VolumeTotal,
                   o.Duration, o.IssuedAt, o.LocationId, o.Range
            FROM order_infos o
            INNER JOIN market_items mi ON o.MarketItemId = mi.Id
            WHERE mi.StructureId = @structureId AND mi.TypeId = @typeId
            ORDER BY o.IsBuyOrder ASC,
                     CASE WHEN o.IsBuyOrder = 0 THEN o.Price END ASC,
                     CASE WHEN o.IsBuyOrder = 1 THEN o.Price END DESC
            """;

        var results = await connection.QueryAsync<OrderDetailDto>(sql, new { structureId = structureId.Value, typeId });
        return results.AsList();
    }

    public async Task ReplaceAsync(StructureMarket market, IProgress<(int completed, int total)>? progress = null)
    {
        using var span = InfraObservability.Tracer.StartActivity("db.structure_market.replace", ActivityKind.Internal);
        span?.SetTag("structure.id", market.Id.Value);
        _logger.LogInformation("Replacing market data for {StructureId} with {ItemCount} items", market.Id.Value, market.Items.Count);

        var connection = (SqliteConnection)_dbContext.Database.GetDbConnection();
        await connection.OpenAsync();

        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync();

        // Cascade delete existing data for this structure
        using (var deleteCmd = connection.CreateCommand())
        {
            deleteCmd.Transaction = transaction;
            deleteCmd.CommandText = "DELETE FROM structure_markets WHERE id = @id";
            deleteCmd.Parameters.AddWithValue("@id", market.Id.Value);
            await deleteCmd.ExecuteNonQueryAsync();
        }

        // Insert structure_markets header
        using (var headerCmd = connection.CreateCommand())
        {
            headerCmd.Transaction = transaction;
            headerCmd.CommandText = """
                INSERT INTO structure_markets (id, StructureName, SyncedAt, TotalOrderCount, created_at, updated_at)
                VALUES (@id, @name, @syncedAt, @totalOrders, @createdAt, @updatedAt)
                """;
            headerCmd.Parameters.AddWithValue("@id", market.Id.Value);
            headerCmd.Parameters.AddWithValue("@name", market.StructureName);
            headerCmd.Parameters.AddWithValue("@syncedAt", FormatInstant(market.SyncedAt));
            headerCmd.Parameters.AddWithValue("@totalOrders", market.TotalOrderCount);
            headerCmd.Parameters.AddWithValue("@createdAt", FormatInstant(market.CreatedAt));
            headerCmd.Parameters.AddWithValue("@updatedAt", FormatInstant(market.UpdatedAt));
            await headerCmd.ExecuteNonQueryAsync();
        }

        // Prepared statement for market_items with RETURNING to get auto-increment PK
        using var itemCmd = connection.CreateCommand();
        itemCmd.Transaction = transaction;
        itemCmd.CommandText = """
            INSERT INTO market_items (StructureId, TypeId, TypeName, category_path, Volume, created_at, updated_at)
            VALUES (@structureId, @typeId, @typeName, @categoryPath, @volume, @createdAt, @updatedAt)
            RETURNING id
            """;
        var itemStructureId = itemCmd.Parameters.Add("@structureId", SqliteType.Integer);
        var itemTypeId = itemCmd.Parameters.Add("@typeId", SqliteType.Integer);
        var itemTypeName = itemCmd.Parameters.Add("@typeName", SqliteType.Text);
        var itemCategoryPath = itemCmd.Parameters.Add("@categoryPath", SqliteType.Text);
        var itemVolume = itemCmd.Parameters.Add("@volume", SqliteType.Real);
        var itemCreatedAt = itemCmd.Parameters.Add("@createdAt", SqliteType.Text);
        var itemUpdatedAt = itemCmd.Parameters.Add("@updatedAt", SqliteType.Text);
        itemCmd.Prepare();

        // Prepared statement for order_infos
        using var orderCmd = connection.CreateCommand();
        orderCmd.Transaction = transaction;
        orderCmd.CommandText = """
            INSERT INTO order_infos (id, MarketItemId, IsBuyOrder, Price, VolumeRemaining, VolumeTotal,
                                     Duration, IssuedAt, LocationId, Range, created_at, updated_at)
            VALUES (@id, @marketItemId, @isBuyOrder, @price, @volRemain, @volTotal,
                    @duration, @issuedAt, @locationId, @range, @createdAt, @updatedAt)
            """;
        var orderId = orderCmd.Parameters.Add("@id", SqliteType.Integer);
        var orderMarketItemId = orderCmd.Parameters.Add("@marketItemId", SqliteType.Integer);
        var orderIsBuyOrder = orderCmd.Parameters.Add("@isBuyOrder", SqliteType.Integer);
        var orderPrice = orderCmd.Parameters.Add("@price", SqliteType.Real);
        var orderVolRemain = orderCmd.Parameters.Add("@volRemain", SqliteType.Integer);
        var orderVolTotal = orderCmd.Parameters.Add("@volTotal", SqliteType.Integer);
        var orderDuration = orderCmd.Parameters.Add("@duration", SqliteType.Integer);
        var orderIssuedAt = orderCmd.Parameters.Add("@issuedAt", SqliteType.Text);
        var orderLocationId = orderCmd.Parameters.Add("@locationId", SqliteType.Integer);
        var orderRange = orderCmd.Parameters.Add("@range", SqliteType.Text);
        var orderCreatedAt = orderCmd.Parameters.Add("@createdAt", SqliteType.Text);
        var orderUpdatedAt = orderCmd.Parameters.Add("@updatedAt", SqliteType.Text);
        orderCmd.Prepare();

        var items = market.Items;
        var total = items.Count;

        for (var i = 0; i < total; i++)
        {
            var item = items[i];

            // Insert market_item and get auto-generated PK
            itemStructureId.Value = item.StructureId.Value;
            itemTypeId.Value = item.TypeId;
            itemTypeName.Value = item.TypeName;
            itemCategoryPath.Value = item.CategoryPathRaw;
            itemVolume.Value = item.Volume.HasValue ? item.Volume.Value : DBNull.Value;
            itemCreatedAt.Value = FormatInstant(item.CreatedAt);
            itemUpdatedAt.Value = FormatInstant(item.UpdatedAt);

            var marketItemId = Convert.ToInt32(await itemCmd.ExecuteScalarAsync());

            // Insert all orders for this item
            foreach (var order in item.Orders)
            {
                orderId.Value = order.Id;
                orderMarketItemId.Value = marketItemId;
                orderIsBuyOrder.Value = order.IsBuyOrder ? 1 : 0;
                orderPrice.Value = order.Price;
                orderVolRemain.Value = order.VolumeRemaining;
                orderVolTotal.Value = order.VolumeTotal;
                orderDuration.Value = order.Duration;
                orderIssuedAt.Value = order.IssuedAt.ToString("O");
                orderLocationId.Value = order.LocationId;
                orderRange.Value = order.Range;
                orderCreatedAt.Value = FormatInstant(order.CreatedAt);
                orderUpdatedAt.Value = FormatInstant(order.UpdatedAt);

                await orderCmd.ExecuteNonQueryAsync();
            }

            // Report progress every 100 items
            if ((i + 1) % 100 == 0 || i == total - 1)
                progress?.Report((i + 1, total));
        }

        await transaction.CommitAsync();
        _logger.LogInformation("Replaced market data for {StructureId}: {ItemCount} items persisted", market.Id.Value, market.Items.Count);

        // WAL checkpoint to prevent unbounded WAL growth after bulk write
        using var checkpointCmd = connection.CreateCommand();
        checkpointCmd.CommandText = "PRAGMA wal_checkpoint(TRUNCATE)";
        await checkpointCmd.ExecuteNonQueryAsync();
    }

    /// <summary>
    /// Returns distinct TypeIds where the stored TypeName indicates the SDE didn't know the type at sync time.
    /// </summary>
    public async Task<List<int>> GetUnknownTypeIdsAsync()
    {
        using var span = InfraObservability.Tracer.StartActivity("db.structure_market.get_unknown_type_ids", ActivityKind.Internal);
        _logger.LogDebug("Getting unknown type IDs");

        using var connection = new SqliteConnection(_readConnectionString);
        var results = await connection.QueryAsync<int>(
            "SELECT DISTINCT TypeId FROM market_items WHERE TypeName LIKE 'Unknown (%)'");
        return results.ToList();
    }

    /// <summary>
    /// Updates only the Volume for all market_items matching the given TypeId.
    /// </summary>
    public async Task UpdateVolumeAsync(int typeId, double volume)
    {
        using var span = InfraObservability.Tracer.StartActivity("db.structure_market.update_volume", ActivityKind.Internal);
        _logger.LogDebug("Updating volume for type {TypeId} to {Volume}", typeId, volume);

        var connection = (SqliteConnection)_dbContext.Database.GetDbConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "UPDATE market_items SET Volume = @volume WHERE TypeId = @typeId";
        cmd.Parameters.AddWithValue("@volume", volume);
        cmd.Parameters.AddWithValue("@typeId", typeId);
        await cmd.ExecuteNonQueryAsync();
    }

    /// <summary>
    /// Updates TypeName, category_path, and Volume for all market_items matching the given TypeId.
    /// </summary>
    public async Task UpdateTypeInfoAsync(int typeId, string typeName, string categoryPath, double? volume)
    {
        using var span = InfraObservability.Tracer.StartActivity("db.structure_market.update_type_info", ActivityKind.Internal);
        _logger.LogDebug("Updating type info for type {TypeId}", typeId);

        var connection = (SqliteConnection)_dbContext.Database.GetDbConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            UPDATE market_items
            SET TypeName = @typeName, category_path = @categoryPath, Volume = @volume
            WHERE TypeId = @typeId
            """;
        cmd.Parameters.AddWithValue("@typeName", typeName);
        cmd.Parameters.AddWithValue("@categoryPath", categoryPath);
        cmd.Parameters.AddWithValue("@volume", volume.HasValue ? volume.Value : DBNull.Value);
        cmd.Parameters.AddWithValue("@typeId", typeId);
        await cmd.ExecuteNonQueryAsync();
    }
}
