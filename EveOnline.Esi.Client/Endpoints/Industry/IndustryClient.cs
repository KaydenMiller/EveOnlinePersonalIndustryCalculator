using EveOnline.Esi.Client.Endpoints.Industry.Models;
using Flurl.Http;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Logging;

namespace EveOnline.Esi.Client.Endpoints.Industry;

public class IndustryClient : EsiClientBase
{
    public IndustryClient(
        IHttpClientFactory clientFactory,
        HybridCache cache,
        ILogger<IndustryClient> logger) : base(clientFactory, cache, logger)
    {
    }

    /// <summary>
    /// Return a list of industry facilities.
    ///
    /// This route is cached for an hour.
    /// </summary>
    public async Task<IEnumerable<IndustryFacility>> ListIndustryFacilities()
    {
        using var span = Observability.Tracer.StartActivity();

        var cacheKey = "industry-facilities";
        var result = await Cache.GetOrCreateAsync<IEnumerable<IndustryFacility>>(cacheKey, async (token) =>
        {
            span.SetCacheKey(cacheKey);

            var hash = await Cache.GetOrCreateHashAsync(cacheKey, null, token);
            var response = await Client
                .Request()
                .AppendPathSegment("/industry")
                .AppendPathSegment("facilities")
                .WithIfNoneMatchHeader(hash)
                .GetAsync(cancellationToken: token);
            _ = await Cache.GetOrCreateHashAsync(response, cacheKey, token);
            var result = await response.GetJsonAsync<IEnumerable<IndustryFacility>>();
            
            return result ?? [];
        }, new HybridCacheEntryOptions()
        {
            LocalCacheExpiration = TimeSpan.FromHours(1),
            Expiration = TimeSpan.FromHours(1),
        });
        
        return result;
    }

    /// <summary>
    /// Return cost indices for solar systems.
    ///
    /// This route is cached for an hour.
    /// </summary>
    public async Task<IEnumerable<CostIndex>> ListSolarSystemCostIndices()
    {
        using var span = Observability.Tracer.StartActivity();

        var cacheKey = "solar-system-cost-indices";
        var result = await Cache.GetOrCreateAsync(cacheKey, async (token) =>
        {
            span.SetCacheKey(cacheKey);

            var hash = await Cache.GetOrCreateHashAsync(cacheKey, null, token);
            var response = await Client
                .Request()
                .AppendPathSegment("/industry")
                .AppendPathSegment("systems")
                .WithIfNoneMatchHeader(hash)
                .GetAsync(cancellationToken: token);
            _ = await Cache.GetOrCreateHashAsync(response, cacheKey, token);
            var result = await response.GetJsonAsync<IEnumerable<CostIndex>>();

            return result ?? [];
        }, new HybridCacheEntryOptions()
        {
            LocalCacheExpiration = TimeSpan.FromHours(1),
            Expiration = TimeSpan.FromHours(1),
        });

        return result;
    }
}