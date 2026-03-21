using System.Collections.Generic;
using System.Threading.Tasks;
using EveOnline.Core.Ids;
using EveOnline.Industry.Domain.Aggregates.Asset;
using NodaTime;

namespace EveOnline.Industry.Domain.Repositories;

public interface IAssetRepository
{
    Task<List<CharacterAsset>> GetAssetsAsync(CharacterId characterId);
    Task<List<CharacterAsset>> GetAssetsAtLocationAsync(CharacterId characterId, long locationId);
    Task<Dictionary<int, long>> GetMaterialQuantitiesAsync(CharacterId characterId);
    Task<long> GetQuantityOfTypeAsync(CharacterId characterId, int typeId);
    Task UpsertAssetsAsync(CharacterId characterId, List<CharacterAsset> assets);
    Task<List<AssetLocationSummaryDto>> GetLocationSummariesAsync(CharacterId characterId);
    Task<Instant?> GetLatestSyncTimeAsync(CharacterId characterId);
}

public class AssetLocationSummaryDto
{
    public long LocationId { get; set; }
    public string? LocationName { get; set; }
    public string LocationType { get; set; } = "";
    public int ItemCount { get; set; }
    public int UniqueTypeCount { get; set; }
}
