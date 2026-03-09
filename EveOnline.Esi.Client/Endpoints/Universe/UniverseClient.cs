using EveOnline.Core.Ids;
using EveOnline.Esi.Client.Endpoints.Universe.Models;
using Flurl.Http;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Logging;

namespace EveOnline.Esi.Client.Endpoints.Universe;

public class UniverseClient : EsiClientBase
{
    public UniverseClient(
        IHttpClientFactory clientFactory,
        HybridCache cache,
        ILogger<UniverseClient> logger) : base(clientFactory, cache, logger)
    {
    }

    /// <summary>
    /// Get information about a structure.
    ///
    /// This route is cached for 1 hour (structure names rarely change).
    /// </summary>
    public async Task<StructureInfo> GetStructureInfoAsync(StructureId structureId)
    {
        var cacheKey = $"universe-structure-{structureId}-info";

        var result = await GetOrCreateCachedAsync(cacheKey, async (token) =>
        {
            var response = await Client
                .Request()
                .AppendPathSegment("universe")
                .AppendPathSegment("structures")
                .AppendPathSegment(structureId)
                .GetJsonAsync<StructureInfo>(cancellationToken: token);

            return response;
        }, new HybridCacheEntryOptions
        {
            LocalCacheExpiration = TimeSpan.FromHours(1),
            Expiration = TimeSpan.FromHours(1)
        });

        return result;
    }
}
