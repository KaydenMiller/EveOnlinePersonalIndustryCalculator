using System.Diagnostics;
using EveOnline.Core.Ids;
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
        using var scope = BeginEsiScope(new Dictionary<string, object>());
        using var span = Observability.Tracer.StartActivity("esi.industry.list_facilities", ActivityKind.Client);

        var cacheKey = "industry-facilities";
        var result = await GetOrCreateCachedAsync<IEnumerable<IndustryFacility>>(cacheKey, async (token) =>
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
        using var scope = BeginEsiScope(new Dictionary<string, object>());
        using var span = Observability.Tracer.StartActivity("esi.industry.list_cost_indices", ActivityKind.Client);

        var cacheKey = "solar-system-cost-indices";
        var result = await GetOrCreateCachedAsync(cacheKey, async (token) =>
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

    /// <summary>
    /// List industry jobs placed by a character.
    ///
    /// This route is cached for 5 minutes.
    /// </summary>
    public async Task<IEnumerable<EsiIndustryJob>> GetCharacterIndustryJobsAsync(
        CharacterId characterId,
        bool includeCompleted = true,
        CancellationToken cancellationToken = default)
    {
        using var scope = BeginEsiScope(new Dictionary<string, object>
        {
            ["CharacterId"] = characterId.Value
        });
        using var span = Observability.Tracer.StartActivity("esi.character.get_industry_jobs", ActivityKind.Client)
            .SetCharacterId(characterId);

        var cacheKey = $"character-{characterId}-industry-jobs-{includeCompleted}";
        var result = await GetOrCreateCachedAsync(cacheKey, async (token) =>
        {
            span.SetCacheKey(cacheKey);

            var hash = await Cache.GetOrCreateHashAsync(cacheKey, null, token);
            var response = await Client
                .Request()
                .AppendPathSegment("characters")
                .AppendPathSegment(characterId)
                .AppendPathSegment("industry")
                .AppendPathSegment("jobs")
                .SetQueryParam("include_completed", includeCompleted)
                .WithIfNoneMatchHeader(hash)
                .GetAsync(cancellationToken: token);
            _ = await Cache.GetOrCreateHashAsync(response, cacheKey, token);
            var result = await response.GetJsonAsync<IEnumerable<EsiIndustryJob>>();

            return result ?? [];
        }, new HybridCacheEntryOptions()
        {
            LocalCacheExpiration = TimeSpan.FromMinutes(5),
            Expiration = TimeSpan.FromMinutes(5),
        }, cancellationToken);

        return result;
    }

    /// <summary>
    /// Return a list of the characters blueprints.
    ///
    /// This route is cached for 1 hour.
    /// </summary>
    public async Task<IEnumerable<EsiBlueprint>> GetCharacterBlueprintsAsync(
        CharacterId characterId,
        CancellationToken cancellationToken = default)
    {
        using var scope = BeginEsiScope(new Dictionary<string, object>
        {
            ["CharacterId"] = characterId.Value
        });
        using var span = Observability.Tracer.StartActivity("esi.character.get_blueprints", ActivityKind.Client)
            .SetCharacterId(characterId);

        var cacheKey = $"character-{characterId}-blueprints";
        var result = await GetOrCreateCachedAsync(cacheKey, async (token) =>
        {
            span.SetCacheKey(cacheKey);

            var hash = await Cache.GetOrCreateHashAsync(cacheKey, null, token);
            var response = await Client
                .Request()
                .AppendPathSegment("characters")
                .AppendPathSegment(characterId)
                .AppendPathSegment("blueprints")
                .WithIfNoneMatchHeader(hash)
                .GetAsync(cancellationToken: token);
            _ = await Cache.GetOrCreateHashAsync(response, cacheKey, token);
            var result = await response.GetJsonAsync<IEnumerable<EsiBlueprint>>();

            return result ?? [];
        }, new HybridCacheEntryOptions()
        {
            LocalCacheExpiration = TimeSpan.FromHours(1),
            Expiration = TimeSpan.FromHours(1),
        }, cancellationToken);

        return result;
    }
}