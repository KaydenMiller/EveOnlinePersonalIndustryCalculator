using EveOnline.Core.Ids;
using EveOnline.Industry.Domain.Aggregates.Market;

namespace EveOnline.Industry.Domain.Repositories;

public interface IStructureMarketRepository
{
    Task ReplaceAsync(StructureMarket market, IProgress<(int completed, int total)>? progress = null);
    Task<bool> HasData(StructureId structureId);
    Task<DateTimeOffset?> GetLatestSyncTimeAsync();
}
