using System.Text;
using EveOnline.Core.Ids;
using EveOnline.Industry.Domain.Aggregates.Market;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EveOnline.Industry.Infrastructure.Local.Persistance;

public class StructureMarketRepository
{
    private readonly LocalDbContext _dbContext;

    public StructureMarketRepository(LocalDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<StructureMarket?> GetByStructureId(StructureId structureId)
    {
        return await _dbContext.StructureMarkets
            .Include(m => m.Items)
            .ThenInclude(i => i.Orders)
            .SingleOrDefaultAsync(m => m.Id == structureId);
    }

    public async Task<List<StructureMarket>> GetAll()
    {
        return await _dbContext.StructureMarkets
            .Include(m => m.Items)
            .ThenInclude(i => i.Orders)
            .ToListAsync();
    }

    public async Task<bool> HasData(StructureId structureId)
    {
        return await _dbContext.StructureMarkets
            .AnyAsync(m => m.Id == structureId);
    }

    public async Task<DateTimeOffset?> GetLatestSyncTimeAsync()
    {
        var latest = await _dbContext.StructureMarkets
            .OrderByDescending(m => m.SyncedAt)
            .FirstOrDefaultAsync();

        return latest?.SyncedAt.ToDateTimeOffset();
    }

    public async Task<List<MarketComparisonDto>> CompareStructuresAsync(
        long sourceStructureId,
        long destStructureId,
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
        var connection = _dbContext.Database.GetDbConnection();
        await connection.OpenAsync();

        await using var command = connection.CreateCommand();

        var sql = new StringBuilder("""
            WITH source_agg AS (
                SELECT mi.TypeId, mi.TypeName, mi.category_path, mi.Volume,
                    MIN(CASE WHEN o.IsBuyOrder = 0 THEN o.Price END) AS BestSellPrice,
                    MAX(CASE WHEN o.IsBuyOrder = 1 THEN o.Price END) AS BestBuyPrice,
                    COALESCE(SUM(CASE WHEN o.IsBuyOrder = 0 THEN o.VolumeRemaining END), 0) AS SellVolume,
                    COALESCE(SUM(CASE WHEN o.IsBuyOrder = 1 THEN o.VolumeRemaining END), 0) AS BuyVolume
                FROM market_items mi
                INNER JOIN order_infos o ON o.MarketItemId = mi.Id
                WHERE mi.StructureId = @sourceId
                GROUP BY mi.TypeId, mi.TypeName, mi.category_path, mi.Volume
            ),
            dest_agg AS (
                SELECT mi.TypeId, mi.TypeName, mi.category_path,
                    MIN(CASE WHEN o.IsBuyOrder = 0 THEN o.Price END) AS BestSellPrice,
                    MAX(CASE WHEN o.IsBuyOrder = 1 THEN o.Price END) AS BestBuyPrice,
                    COALESCE(SUM(CASE WHEN o.IsBuyOrder = 0 THEN o.VolumeRemaining END), 0) AS SellVolume,
                    COALESCE(SUM(CASE WHEN o.IsBuyOrder = 1 THEN o.VolumeRemaining END), 0) AS BuyVolume
                FROM market_items mi
                INNER JOIN order_infos o ON o.MarketItemId = mi.Id
                WHERE mi.StructureId = @destId
                GROUP BY mi.TypeId, mi.TypeName, mi.category_path
            )
            SELECT s.TypeId, s.TypeName, s.category_path AS CategoryPath, s.Volume,
                s.BestSellPrice AS SourceBestSell, s.BestBuyPrice AS SourceBestBuy,
                s.SellVolume AS SourceSellVolume, s.BuyVolume AS SourceBuyVolume,
                d.BestSellPrice AS DestBestSell, d.BestBuyPrice AS DestBestBuy,
                d.SellVolume AS DestSellVolume, d.BuyVolume AS DestBuyVolume,
                (d.BestBuyPrice - s.BestSellPrice) AS Margin,
                CASE WHEN s.BestSellPrice > 0
                    THEN (d.BestBuyPrice - s.BestSellPrice) / s.BestSellPrice * 100.0
                    ELSE NULL END AS MarginPercent
            FROM source_agg s
            INNER JOIN dest_agg d ON s.TypeId = d.TypeId
            WHERE 1=1
            """);

        command.Parameters.Add(new SqliteParameter("@sourceId", sourceStructureId));
        command.Parameters.Add(new SqliteParameter("@destId", destStructureId));

        if (minSellPrice.HasValue)
        {
            sql.Append(" AND s.BestSellPrice >= @minSellPrice");
            command.Parameters.Add(new SqliteParameter("@minSellPrice", minSellPrice.Value));
        }
        if (maxSellPrice.HasValue)
        {
            sql.Append(" AND s.BestSellPrice <= @maxSellPrice");
            command.Parameters.Add(new SqliteParameter("@maxSellPrice", maxSellPrice.Value));
        }
        if (minSellVolume.HasValue)
        {
            sql.Append(" AND s.SellVolume >= @minSellVolume");
            command.Parameters.Add(new SqliteParameter("@minSellVolume", minSellVolume.Value));
        }
        if (maxSellVolume.HasValue)
        {
            sql.Append(" AND s.SellVolume <= @maxSellVolume");
            command.Parameters.Add(new SqliteParameter("@maxSellVolume", maxSellVolume.Value));
        }
        if (minDestSellVolume.HasValue)
        {
            sql.Append(" AND d.SellVolume >= @minDestSellVolume");
            command.Parameters.Add(new SqliteParameter("@minDestSellVolume", minDestSellVolume.Value));
        }
        if (maxDestSellVolume.HasValue)
        {
            sql.Append(" AND d.SellVolume <= @maxDestSellVolume");
            command.Parameters.Add(new SqliteParameter("@maxDestSellVolume", maxDestSellVolume.Value));
        }
        if (minMargin.HasValue)
        {
            sql.Append(" AND (d.BestBuyPrice - s.BestSellPrice) >= @minMargin");
            command.Parameters.Add(new SqliteParameter("@minMargin", minMargin.Value));
        }
        if (maxMargin.HasValue)
        {
            sql.Append(" AND (d.BestBuyPrice - s.BestSellPrice) <= @maxMargin");
            command.Parameters.Add(new SqliteParameter("@maxMargin", maxMargin.Value));
        }
        if (minMarginPercent.HasValue)
        {
            sql.Append(" AND CASE WHEN s.BestSellPrice > 0 THEN (d.BestBuyPrice - s.BestSellPrice) / s.BestSellPrice * 100.0 ELSE NULL END >= @minMarginPct");
            command.Parameters.Add(new SqliteParameter("@minMarginPct", minMarginPercent.Value));
        }
        if (maxMarginPercent.HasValue)
        {
            sql.Append(" AND CASE WHEN s.BestSellPrice > 0 THEN (d.BestBuyPrice - s.BestSellPrice) / s.BestSellPrice * 100.0 ELSE NULL END <= @maxMarginPct");
            command.Parameters.Add(new SqliteParameter("@maxMarginPct", maxMarginPercent.Value));
        }
        if (minVolume.HasValue)
        {
            sql.Append(" AND s.Volume >= @minVolume");
            command.Parameters.Add(new SqliteParameter("@minVolume", minVolume.Value));
        }
        if (maxVolume.HasValue)
        {
            sql.Append(" AND s.Volume <= @maxVolume");
            command.Parameters.Add(new SqliteParameter("@maxVolume", maxVolume.Value));
        }
        if (excludedTypeIds is { Count: > 0 })
        {
            // Build parameterized IN list: @ex0, @ex1, ...
            var paramNames = new List<string>(excludedTypeIds.Count);
            for (var i = 0; i < excludedTypeIds.Count; i++)
            {
                var paramName = $"@ex{i}";
                paramNames.Add(paramName);
                command.Parameters.Add(new SqliteParameter(paramName, excludedTypeIds[i]));
            }
            sql.Append($" AND s.TypeId NOT IN ({string.Join(',', paramNames)})");
        }

        sql.Append(" ORDER BY Margin DESC");
        sql.Append(" LIMIT @maxResults");
        command.Parameters.Add(new SqliteParameter("@maxResults", maxResults));

        command.CommandText = sql.ToString();

        var results = new List<MarketComparisonDto>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            results.Add(new MarketComparisonDto
            {
                TypeId = reader.GetInt64(reader.GetOrdinal("TypeId")),
                TypeName = reader.GetString(reader.GetOrdinal("TypeName")),
                CategoryPath = reader.IsDBNull(reader.GetOrdinal("CategoryPath"))
                    ? string.Empty
                    : reader.GetString(reader.GetOrdinal("CategoryPath")),
                Volume = reader.IsDBNull(reader.GetOrdinal("Volume"))
                    ? null : reader.GetDouble(reader.GetOrdinal("Volume")),
                SourceBestSell = reader.IsDBNull(reader.GetOrdinal("SourceBestSell"))
                    ? null : reader.GetDouble(reader.GetOrdinal("SourceBestSell")),
                SourceBestBuy = reader.IsDBNull(reader.GetOrdinal("SourceBestBuy"))
                    ? null : reader.GetDouble(reader.GetOrdinal("SourceBestBuy")),
                SourceSellVolume = reader.GetInt64(reader.GetOrdinal("SourceSellVolume")),
                SourceBuyVolume = reader.GetInt64(reader.GetOrdinal("SourceBuyVolume")),
                DestBestSell = reader.IsDBNull(reader.GetOrdinal("DestBestSell"))
                    ? null : reader.GetDouble(reader.GetOrdinal("DestBestSell")),
                DestBestBuy = reader.IsDBNull(reader.GetOrdinal("DestBestBuy"))
                    ? null : reader.GetDouble(reader.GetOrdinal("DestBestBuy")),
                DestSellVolume = reader.GetInt64(reader.GetOrdinal("DestSellVolume")),
                DestBuyVolume = reader.GetInt64(reader.GetOrdinal("DestBuyVolume")),
                Margin = reader.IsDBNull(reader.GetOrdinal("Margin"))
                    ? null : reader.GetDouble(reader.GetOrdinal("Margin")),
                MarginPercent = reader.IsDBNull(reader.GetOrdinal("MarginPercent"))
                    ? null : reader.GetDouble(reader.GetOrdinal("MarginPercent"))
            });
        }

        return results;
    }

    public async Task<List<MarketItemSummaryDto>> GetItemSummariesAsync(StructureId structureId)
    {
        var connection = _dbContext.Database.GetDbConnection();
        await connection.OpenAsync();

        await using var command = connection.CreateCommand();
        command.CommandText = """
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

        command.Parameters.Add(new SqliteParameter("@structureId", structureId.Value));

        var results = new List<MarketItemSummaryDto>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            results.Add(new MarketItemSummaryDto
            {
                TypeId = reader.GetInt64(reader.GetOrdinal("TypeId")),
                TypeName = reader.GetString(reader.GetOrdinal("TypeName")),
                CategoryPath = reader.IsDBNull(reader.GetOrdinal("CategoryPath"))
                    ? string.Empty
                    : reader.GetString(reader.GetOrdinal("CategoryPath")),
                Volume = reader.IsDBNull(reader.GetOrdinal("Volume"))
                    ? null : reader.GetDouble(reader.GetOrdinal("Volume")),
                BestSellPrice = reader.IsDBNull(reader.GetOrdinal("BestSellPrice"))
                    ? null : reader.GetDouble(reader.GetOrdinal("BestSellPrice")),
                BestBuyPrice = reader.IsDBNull(reader.GetOrdinal("BestBuyPrice"))
                    ? null : reader.GetDouble(reader.GetOrdinal("BestBuyPrice")),
                TotalSellVolume = reader.GetInt64(reader.GetOrdinal("TotalSellVolume")),
                TotalBuyVolume = reader.GetInt64(reader.GetOrdinal("TotalBuyVolume")),
                SellOrderCount = reader.GetInt32(reader.GetOrdinal("SellOrderCount")),
                BuyOrderCount = reader.GetInt32(reader.GetOrdinal("BuyOrderCount"))
            });
        }

        return results;
    }

    public async Task<List<OrderDetailDto>> GetOrdersForTypeAsync(StructureId structureId, long typeId)
    {
        var connection = _dbContext.Database.GetDbConnection();
        await connection.OpenAsync();

        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT o.Id AS OrderId, o.IsBuyOrder, o.Price, o.VolumeRemaining, o.VolumeTotal,
                   o.Duration, o.IssuedAt, o.LocationId, o.Range
            FROM order_infos o
            INNER JOIN market_items mi ON o.MarketItemId = mi.Id
            WHERE mi.StructureId = @structureId AND mi.TypeId = @typeId
            ORDER BY o.IsBuyOrder ASC,
                     CASE WHEN o.IsBuyOrder = 0 THEN o.Price END ASC,
                     CASE WHEN o.IsBuyOrder = 1 THEN o.Price END DESC
            """;

        command.Parameters.Add(new SqliteParameter("@structureId", structureId.Value));
        command.Parameters.Add(new SqliteParameter("@typeId", typeId));

        var results = new List<OrderDetailDto>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            results.Add(new OrderDetailDto
            {
                OrderId = reader.GetInt64(reader.GetOrdinal("OrderId")),
                IsBuyOrder = reader.GetBoolean(reader.GetOrdinal("IsBuyOrder")),
                Price = reader.GetDouble(reader.GetOrdinal("Price")),
                VolumeRemaining = reader.GetInt64(reader.GetOrdinal("VolumeRemaining")),
                VolumeTotal = reader.GetInt64(reader.GetOrdinal("VolumeTotal")),
                Duration = reader.GetInt32(reader.GetOrdinal("Duration")),
                IssuedAt = reader.GetString(reader.GetOrdinal("IssuedAt")),
                LocationId = reader.GetInt64(reader.GetOrdinal("LocationId")),
                Range = reader.GetString(reader.GetOrdinal("Range"))
            });
        }

        return results;
    }

    public async Task ReplaceAsync(StructureMarket market, IProgress<(int completed, int total)>? progress = null)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync();

        // Fast cascade delete via raw SQL — avoids loading the full entity graph
        await _dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"DELETE FROM structure_markets WHERE id = {market.Id.Value}");

        // Bulk insert with change detection disabled for performance
        var previousAutoDetect = _dbContext.ChangeTracker.AutoDetectChangesEnabled;
        _dbContext.ChangeTracker.AutoDetectChangesEnabled = false;
        try
        {
            // Insert aggregate root header only (no graph traversal)
            _dbContext.Entry(market).State = EntityState.Added;
            await _dbContext.SaveChangesAsync();
            _dbContext.ChangeTracker.Clear();

            // Batch insert items with their orders for progress reporting
            var items = market.Items;
            var total = items.Count;
            const int batchSize = 500;

            for (var i = 0; i < total; i += batchSize)
            {
                var end = Math.Min(i + batchSize, total);
                for (var j = i; j < end; j++)
                {
                    _dbContext.MarketItems.Add(items[j]);
                }

                await _dbContext.SaveChangesAsync();
                _dbContext.ChangeTracker.Clear();
                progress?.Report((end, total));
            }
        }
        finally
        {
            _dbContext.ChangeTracker.AutoDetectChangesEnabled = previousAutoDetect;
            _dbContext.ChangeTracker.Clear();
        }

        await transaction.CommitAsync();
    }
}
