using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using EveOnline.Industry.Domain.Aggregates.MarketHistory;

namespace EveOnline.Industry.Domain.Repositories;

public interface IMarketHistoryRepository
{
    Task<Dictionary<long, double>> GetAverageDailyVolumeAsync(long regionId, IReadOnlyList<long> typeIds, int days = 30);
    Task<List<MarketHistoryEntry>> GetHistoryForTypeAsync(long regionId, long typeId, int days = 90);
    Task UpsertHistoryAsync(long regionId, long typeId, IEnumerable<MarketHistoryEntry> entries);
    Task<DateTimeOffset?> GetLatestFetchTimeAsync(long regionId, long typeId);
    Task<List<long>> GetStaleTypeIdsAsync(long regionId, IReadOnlyList<long> typeIds, TimeSpan stalenessThreshold);
}
