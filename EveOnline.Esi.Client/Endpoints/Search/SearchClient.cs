using EveOnline.Core.Ids;
using EveOnline.Esi.Client.Endpoints.Search.Models;
using Flurl.Http;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Logging;

namespace EveOnline.Esi.Client.Endpoints.Search;

public class SearchClient : EsiClientBase
{
    public SearchClient(
        IHttpClientFactory clientFactory,
        HybridCache cache,
        ILogger<SearchClient> logger) : base(clientFactory, cache, logger)
    {
    }

    /// <summary>
    /// Search for structures by name using a character's search scope.
    ///
    /// ESI requires a minimum of 3 characters for the search term.
    /// This route is cached for 30 seconds (search results are ephemeral).
    /// </summary>
    public async Task<List<long>> SearchStructuresAsync(CharacterId characterId, string searchTerm)
    {
        if (searchTerm.Length < 3)
            return [];

        var cacheKey = $"search-structures-{characterId}-{searchTerm.ToLowerInvariant()}";

        var result = await GetOrCreateCachedAsync(cacheKey, async (token) =>
        {
            var response = await Client
                .Request()
                .AppendPathSegment("characters")
                .AppendPathSegment(characterId)
                .AppendPathSegment("search")
                .AppendQueryParam("categories", "structure")
                .AppendQueryParam("search", searchTerm)
                .AppendQueryParam("strict", "false")
                .GetJsonAsync<SearchResult>(cancellationToken: token);

            return response?.Structure ?? [];
        }, new HybridCacheEntryOptions
        {
            LocalCacheExpiration = TimeSpan.FromSeconds(30),
            Expiration = TimeSpan.FromSeconds(30)
        });

        return result;
    }
}
