using EveOnline.Industry.Domain.Aggregates.MarketHistory;

namespace EveOnline.Industry.Domain.Repositories;

public interface IMarketHistoryRepository
{
    Task<Dictionary<long, double>> GetAverageDailyVolumeAsync(long regionId, IReadOnlyList<long> typeIds, int days = 30);
    Task<List<MarketHistoryEntry>> GetHistoryForTypeAsync(long regionId, long typeId, int days = 90);
}
