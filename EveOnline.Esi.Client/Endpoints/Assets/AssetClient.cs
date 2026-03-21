using System.Diagnostics;
using EveOnline.Core.Ids;
using EveOnline.Esi.Client.Endpoints.Assets.Models;
using Flurl.Http;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Logging;

namespace EveOnline.Esi.Client.Endpoints.Assets;

public class AssetClient : EsiClientBase
{
    public AssetClient(
        IHttpClientFactory clientFactory,
        HybridCache cache,
        ILogger<AssetClient> logger) : base(clientFactory, cache, logger)
    {
    }

    /// <summary>
    /// Returns a list of the character's assets on one page.
    /// ESI cache: 3600s (1 hour).
    /// </summary>
    public async Task<IEnumerable<EsiAsset>> GetCharacterAssetsAsync(
        CharacterId characterId,
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        using var scope = BeginEsiScope(new Dictionary<string, object>
        {
            ["CharacterId"] = characterId.Value,
            ["Page"] = page
        });
        using var span = Observability.Tracer.StartActivity("esi.character.get_assets", ActivityKind.Client)
            .SetCharacterId(characterId)
            .SetPageQueryNumber(page);

        var cacheKey = $"character-{characterId}-assets-page-{page}";
        var result = await GetOrCreateCachedAsync(cacheKey, async (token) =>
        {
            span.SetCacheKey(cacheKey);

            var hash = await Cache.GetOrCreateHashAsync(cacheKey, null, token);
            var response = await Client
                .Request()
                .AppendPathSegment("characters")
                .AppendPathSegment(characterId)
                .AppendPathSegment("assets")
                .SetQueryParam("page", page)
                .WithIfNoneMatchHeader(hash)
                .GetAsync(cancellationToken: token);
            _ = await Cache.GetOrCreateHashAsync(response, cacheKey, token);
            var result = await response.GetJsonAsync<IEnumerable<EsiAsset>>();
            return result ?? [];
        }, new HybridCacheEntryOptions
        {
            LocalCacheExpiration = TimeSpan.FromHours(1),
            Expiration = TimeSpan.FromHours(1)
        }, cancellationToken);

        return result;
    }

    /// <summary>
    /// Discovers the total number of pages for character assets by reading the X-Pages response header.
    /// Makes a page-1 GET request and reads the X-Pages header.
    ///
    /// ESI cache: 3600s (1 hour).
    /// </summary>
    public async Task<int> GetCharacterAssetsTotalPagesAsync(
        CharacterId characterId,
        CancellationToken cancellationToken = default)
    {
        using var scope = BeginEsiScope(new Dictionary<string, object>
        {
            ["CharacterId"] = characterId.Value
        });
        using var span = Observability.Tracer.StartActivity("esi.character.get_asset_pages", ActivityKind.Client)
            .SetCharacterId(characterId);

        var cacheKey = $"character-{characterId}-assets-total-pages";
        var result = await GetOrCreateCachedAsync(cacheKey, async (token) =>
        {
            span.SetCacheKey(cacheKey);

            var hash = await Cache.GetOrCreateHashAsync(cacheKey, null, token);
            var response = await Client
                .Request()
                .AppendPathSegment("characters")
                .AppendPathSegment(characterId)
                .AppendPathSegment("assets")
                .SetQueryParam("page", 1)
                .WithIfNoneMatchHeader(hash)
                .GetAsync(cancellationToken: token);
            _ = await Cache.GetOrCreateHashAsync(response, cacheKey, token);

            return ParseTotalPages(response);
        }, new HybridCacheEntryOptions
        {
            LocalCacheExpiration = TimeSpan.FromHours(1),
            Expiration = TimeSpan.FromHours(1)
        }, cancellationToken);

        return result;
    }

    /// <summary>
    /// Resolves user-given names for containers, ships, and other named items.
    /// POST /characters/{character_id}/assets/names/ — batches of up to 1000 item IDs.
    /// Not cached — name changes are real-time.
    /// </summary>
    public async Task<IEnumerable<EsiAssetName>> PostAssetNamesAsync(
        CharacterId characterId,
        IReadOnlyList<long> itemIds,
        CancellationToken cancellationToken = default)
    {
        using var scope = BeginEsiScope(new Dictionary<string, object>
        {
            ["CharacterId"] = characterId.Value
        });
        using var span = Observability.Tracer.StartActivity("esi.character.resolve_asset_names", ActivityKind.Client)
            .SetCharacterId(characterId);
        span?.SetTag("item.count", itemIds.Count);

        var response = await Client
            .Request()
            .AppendPathSegment("characters")
            .AppendPathSegment(characterId)
            .AppendPathSegment("assets")
            .AppendPathSegment("names")
            .PostJsonAsync(itemIds, cancellationToken: cancellationToken);

        var result = await response.GetJsonAsync<IEnumerable<EsiAssetName>>();
        return result ?? [];
    }

    private static int ParseTotalPages(IFlurlResponse response)
    {
        if (response.Headers.TryGetFirst("X-Pages", out var pages) && int.TryParse(pages, out var total))
            return total;
        return 1;
    }
}
