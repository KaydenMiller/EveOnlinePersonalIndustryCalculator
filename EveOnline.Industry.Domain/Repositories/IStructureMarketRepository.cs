using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using EveOnline.Core.Ids;
using EveOnline.Industry.Domain.Aggregates.Market;

namespace EveOnline.Industry.Domain.Repositories;

public interface IStructureMarketRepository
{
    Task ReplaceAsync(StructureMarket market, IProgress<(int completed, int total)>? progress = null);
    Task<bool> HasData(StructureId structureId);
    Task<DateTimeOffset?> GetLatestSyncTimeAsync();
    Task<StructureMarket?> GetByStructureId(StructureId structureId);
    Task<List<StructureMarket>> GetAll();
    Task<List<MarketItemSummaryDto>> GetItemSummariesAsync(StructureId structureId);
    Task<List<OrderDetailDto>> GetOrdersForTypeAsync(StructureId structureId, long typeId);
    Task<List<MarketComparisonDto>> CompareStructuresAsync(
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
        int maxResults = 500);
    Task<List<int>> GetUnknownTypeIdsAsync();
    Task UpdateVolumeAsync(int typeId, double volume);
    Task UpdateTypeInfoAsync(int typeId, string typeName, string categoryPath, double? volume);
}
