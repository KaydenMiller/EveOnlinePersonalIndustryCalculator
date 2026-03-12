namespace EveOnline.Industry.Domain.Repositories;

public interface IMarketHistoryRepository
{
    Task<Dictionary<long, double>> GetAverageDailyVolumeAsync(long regionId, IReadOnlyList<long> typeIds, int days = 30);
}
