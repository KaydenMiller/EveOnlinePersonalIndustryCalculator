using System.Diagnostics;
using EveOnline.Esi.Client.Endpoints.Market.Models;
using EveOnline.Esi.Client.Exceptions;
using EveOnline.Core.Ids;
using Flurl.Http;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Logging;

namespace EveOnline.Esi.Client.Endpoints.Market;

public class MarketClient : EsiClientBase
{
    public MarketClient(
        IHttpClientFactory clientFactory,
        HybridCache cache,
        ILogger<MarketClient> logger) : base(clientFactory, cache, logger)
    {
    }

    /// <summary>
    /// List open market orders placed by a character.
    ///
    /// This route is cached for 20 minutes.
    /// </summary>
    public async Task<IEnumerable<CharacterMarketOrder>> ListOpenOrdersFromCharacter(CharacterId characterId)
    {
        using var scope = BeginEsiScope(new Dictionary<string, object>
        {
            ["CharacterId"] = characterId.Value
        });
        using var span = Observability.Tracer.StartActivity("esi.character.list_open_orders", ActivityKind.Client)
            .SetCharacterId(characterId);

        var cacheKey = $"market-character-{characterId}-open-orders";

        var result = await GetOrCreateCachedAsync(cacheKey, async (token) =>
        {
            span.SetCacheKey(cacheKey);

            var hash = await Cache.GetOrCreateHashAsync(cacheKey, null, token);

            var response = await Client
                .Request()
                .AppendPathSegment("characters")
                .AppendPathSegment(characterId)
                .AppendPathSegment("orders")
                .WithIfNoneMatchHeader(hash)
                .GetAsync(cancellationToken: token);
            await Cache.SetHashAsync(response, cacheKey, token);
            LogRateLimitHeaders(response);
            var result = await response.GetJsonAsync<IEnumerable<CharacterMarketOrder>>();

            return result ?? [];
        }, new HybridCacheEntryOptions()
        {
            LocalCacheExpiration = TimeSpan.FromMinutes(20),
            Expiration = TimeSpan.FromMinutes(20)
        });

        return result;
    }

    /// <summary>
    /// Get a list of item groups.
    ///
    /// This route expires daily at 11:05 UTC
    /// </summary>
    /// <returns></returns>
    public async Task<IEnumerable<long>> GetItemGroups()
    {
        using var scope = BeginEsiScope(new Dictionary<string, object>());
        using var span = Observability.Tracer.StartActivity("esi.market.get_item_groups", ActivityKind.Client);

        var cacheKey = "market-item-groups";
        var result = await GetOrCreateCachedAsync(cacheKey, async (token) =>
        {
            span.SetCacheKey(cacheKey);

            var hash = await Cache.GetOrCreateHashAsync(cacheKey, null, token);
            var response = await Client
                .Request()
                .AppendPathSegment("markets")
                .AppendPathSegment("groups")
                .WithIfNoneMatchHeader(hash)
                .GetAsync(cancellationToken: token);
            await Cache.SetHashAsync(response, cacheKey, token);
            var result = await response.GetJsonAsync<IEnumerable<long>>();

            return result ?? [];
        }, new HybridCacheEntryOptions()
        {
            Expiration = TimeSpan.FromHours(24),
            LocalCacheExpiration = TimeSpan.FromHours(24)
        });

        return result;
    }

    /// <summary>
    /// Get information on an item group.
    ///
    /// This route expires daily at 11:05 UTC
    /// </summary>
    public async Task<IEnumerable<MarketGroup>> GetItemGroupInformation(MarketGroupId marketGroupId)
    {
        using var scope = BeginEsiScope(new Dictionary<string, object>
        {
            ["MarketGroupId"] = marketGroupId.Value
        });
        using var span = Observability.Tracer.StartActivity("esi.market.get_item_group", ActivityKind.Client)
            .SetMarketGroupId(marketGroupId);

        var cacheKey = $"market-item-group-{marketGroupId}-info";
        var result = await GetOrCreateCachedAsync(cacheKey, async (token) =>
        {
            span.SetCacheKey(cacheKey);
            var result = await Client
                .Request()
                .AppendPathSegment("markets")
                .AppendPathSegment("groups")
                .AppendPathSegment(marketGroupId)
                .GetJsonAsync<IEnumerable<MarketGroup>>(cancellationToken: token);
            
            return result ?? [];
        }, new HybridCacheEntryOptions()
        {
            Expiration = TimeSpan.FromHours(24),
            LocalCacheExpiration = TimeSpan.FromHours(24)
        });

        return result;
    }

    /// <summary>
    /// Returns a list of prices.
    /// 
    /// This route is cached for an hour.
    /// </summary>
    public async Task<IEnumerable<MarketPriceItem>> ListMarketPrices()
    {
        using var scope = BeginEsiScope(new Dictionary<string, object>());
        using var span = Observability.Tracer.StartActivity("esi.market.list_prices", ActivityKind.Client);

        var cacheKey = "market-prices";
        var result = await GetOrCreateCachedAsync(cacheKey, async (token) =>
        {
            span.SetCacheKey(cacheKey);
            var result = await Client
                .Request()
                .AppendPathSegment("markets")
                .AppendPathSegment("prices")
                .GetJsonAsync<IEnumerable<MarketPriceItem>>(cancellationToken: token);

            return result ?? [];
        }, new HybridCacheEntryOptions()
        {
            Expiration = TimeSpan.FromHours(1),
            LocalCacheExpiration = TimeSpan.FromHours(1)
        });

        return result;
    }
    
    /// <summary>
    /// Returns all orders in a structure.
    ///
    /// This route is cached for 5 minutes.
    /// </summary>
    /// <param name="structureId">The ESI id of the structure you wish to query</param>
    /// <param name="page">Page number (1-based)</param>
    /// <exception cref="EsiDomainException">Page is required to be >= 1</exception>
    public async Task<IEnumerable<MarketOrder>> ListStructureOrders(StructureId structureId, int page = 1)
    {
        using var scope = BeginEsiScope(new Dictionary<string, object>
        {
            ["StructureId"] = structureId.Value,
            ["Page"] = page
        });
        using var span = Observability.Tracer.StartActivity("esi.market.list_structure_orders", ActivityKind.Client)
            .SetStructureId(structureId)
            .SetPageQueryNumber(page);

        if (page < 1)
            throw new EsiDomainException($"{nameof(ListStructureOrders)} has a requirement for {nameof(page)} to be >= 1");

        var cacheKey = $"market-structure-{structureId}-orders-page-{page}";
        var result = await GetOrCreateCachedAsync(cacheKey, async (token) =>
        {
            span.SetCacheKey(cacheKey);

            var hash = await Cache.GetOrCreateHashAsync(cacheKey, null, token);

            var response = await Client
                .Request()
                .AppendPathSegment("markets")
                .AppendPathSegment("structures")
                .AppendPathSegment(structureId)
                .AppendQueryParam("page", page)
                .WithIfNoneMatchHeader(hash)
                .GetAsync(cancellationToken: token);
            await Cache.SetHashAsync(response, cacheKey, token);
            LogRateLimitHeaders(response);
            var result = await response.GetJsonAsync<IEnumerable<MarketOrder>>();

            return result ?? [];
        }, new HybridCacheEntryOptions()
        {
            Expiration = TimeSpan.FromMinutes(5),
            LocalCacheExpiration = TimeSpan.FromMinutes(5)
        });

        return result;
    }

    /// <summary>
    /// Discovers the total number of pages of orders for a structure.
    /// Makes a page-1 request and reads the X-Pages response header.
    ///
    /// This route is cached for 5 minutes.
    /// </summary>
    public async Task<int> GetStructureOrdersTotalPages(StructureId structureId)
    {
        using var scope = BeginEsiScope(new Dictionary<string, object>
        {
            ["StructureId"] = structureId.Value
        });
        using var span = Observability.Tracer.StartActivity("esi.market.get_structure_order_pages", ActivityKind.Client)
            .SetStructureId(structureId);

        var cacheKey = $"market-structure-{structureId}-total-pages";
        var result = await GetOrCreateCachedAsync(cacheKey, async (token) =>
        {
            span.SetCacheKey(cacheKey);

            var hash = await Cache.GetOrCreateHashAsync(cacheKey, null, token);

            var response = await Client
                .Request()
                .AppendPathSegment("markets")
                .AppendPathSegment("structures")
                .AppendPathSegment(structureId)
                .AppendQueryParam("page", 1)
                .WithIfNoneMatchHeader(hash)
                .GetAsync(cancellationToken: token);
            await Cache.SetHashAsync(response, cacheKey, token);
            LogRateLimitHeaders(response);

            // Warm the page-1 data cache to avoid a duplicate HTTP call in ListStructureOrders
            var pageOneOrders = await response.GetJsonAsync<IEnumerable<MarketOrder>>();
            var pageOneKey = $"market-structure-{structureId}-orders-page-1";
            var pageTtl = new HybridCacheEntryOptions { Expiration = TimeSpan.FromMinutes(5), LocalCacheExpiration = TimeSpan.FromMinutes(5) };
            await Cache.SetAsync(pageOneKey, pageOneOrders ?? [], pageTtl, cancellationToken: token);

            return ParseTotalPages(response);
        }, new HybridCacheEntryOptions()
        {
            Expiration = TimeSpan.FromMinutes(5),
            LocalCacheExpiration = TimeSpan.FromMinutes(5)
        });

        return result;
    }

    /// <summary>
    /// Discovers the total number of pages of orders for a region.
    /// Makes a page-1 request and reads the X-Pages response header.
    ///
    /// This route is cached for 5 minutes.
    /// </summary>
    public async Task<int> GetRegionOrdersTotalPages(RegionId regionId, OrderType orderType)
    {
        using var scope = BeginEsiScope(new Dictionary<string, object>
        {
            ["RegionId"] = regionId.Value,
            ["OrderType"] = orderType.ToString()
        });
        using var span = Observability.Tracer.StartActivity("esi.market.get_region_order_pages", ActivityKind.Client)
            .SetRegionId(regionId)
            .SetOrderType(orderType);

        var cacheKey = $"market-region-{regionId}-total-pages-{orderType.ToString().ToLowerInvariant()}";
        var result = await GetOrCreateCachedAsync(cacheKey, async (token) =>
        {
            span.SetCacheKey(cacheKey);

            var hash = await Cache.GetOrCreateHashAsync(cacheKey, null, token);

            var response = await Client
                .Request()
                .AppendPathSegment("markets")
                .AppendPathSegment(regionId)
                .AppendPathSegment("orders")
                .AppendQueryParam("order_type", orderType.ToString().ToLowerInvariant())
                .AppendQueryParam("page", 1)
                .WithIfNoneMatchHeader(hash)
                .GetAsync(cancellationToken: token);
            await Cache.SetHashAsync(response, cacheKey, token);
            LogRateLimitHeaders(response);

            // Warm the page-1 data cache to avoid a duplicate HTTP call in ListOrdersInRegion
            var pageOneOrders = await response.GetJsonAsync<IEnumerable<RegionMarketOrder>>();
            var pageOneKey = $"market-orders-in-region-{regionId}-page-1-orderType-{orderType.ToString()}-typeFilter-none";
            var pageTtl = new HybridCacheEntryOptions { Expiration = TimeSpan.FromMinutes(5), LocalCacheExpiration = TimeSpan.FromMinutes(5) };
            await Cache.SetAsync(pageOneKey, pageOneOrders ?? [], pageTtl, cancellationToken: token);

            return ParseTotalPages(response);
        }, new HybridCacheEntryOptions()
        {
            Expiration = TimeSpan.FromMinutes(5),
            LocalCacheExpiration = TimeSpan.FromMinutes(5)
        });

        return result;
    }

    /// <summary>
    /// Return a list of historical market statistics for the specified type in a region.
    ///
    /// This route expires daily at 11:05 UTC
    /// </summary>
    public async Task<IEnumerable<HistoricalMarketStatistic>> ListHistoricalMarketStatisticsInRegion(RegionId regionId, TypeId typeId)
    {
        using var scope = BeginEsiScope(new Dictionary<string, object>
        {
            ["RegionId"] = regionId.Value,
            ["TypeId"] = typeId.Value
        });
        using var span = Observability.Tracer.StartActivity("esi.market.list_history", ActivityKind.Client)
            .SetRegionId(regionId)
            .SetTypeId(typeId);

        var cacheKey = $"market-historical-region-{regionId}-statistics-typeid-{typeId}";
        var result = await GetOrCreateCachedAsync(cacheKey, async (token) =>
        {
            span.SetCacheKey(cacheKey);

            var hash = await Cache.GetOrCreateHashAsync(cacheKey, null, token);

            var response = await Client
                .Request()
                .AppendPathSegment("markets")
                .AppendPathSegment(regionId)
                .AppendPathSegment("history")
                .AppendQueryParam("type_id", typeId)
                .WithIfNoneMatchHeader(hash)
                .GetAsync(cancellationToken: token);
            await Cache.SetHashAsync(response, cacheKey, token);
            LogRateLimitHeaders(response);
            var result = await response.GetJsonAsync<IEnumerable<HistoricalMarketStatistic>>();

            return result ?? [];
        }, new HybridCacheEntryOptions()
        {
            LocalCacheExpiration = TimeSpan.FromHours(24),
            Expiration = TimeSpan.FromHours(24)
        });

        return result;
    }

    /// <summary>
    /// Return a list of orders in a region.
    ///
    /// This route is cached for 5 minutes.
    /// </summary>
    /// <exception cref="EsiDomainException">Page is required to be >= 1</exception>
    public async Task<IEnumerable<RegionMarketOrder>> ListOrdersInRegion(RegionId regionId, OrderType orderType, TypeId? typeId, int page = 1)
    {
        using var scope = BeginEsiScope(new Dictionary<string, object>
        {
            ["RegionId"] = regionId.Value,
            ["OrderType"] = orderType.ToString(),
            ["Page"] = page
        });
        using var span = Observability.Tracer.StartActivity("esi.market.list_region_orders", ActivityKind.Client)
            .SetRegionId(regionId)
            .SetOrderType(orderType)
            .SetPageQueryNumber(page);
        
        if (page < 1)
            throw new EsiDomainException($"{nameof(ListOrdersInRegion)} has a requirement for {nameof(page)} to be >= 1");

        var cacheKey =
            $"market-orders-in-region-{regionId}-page-{page}-orderType-{orderType.ToString()}-typeFilter-{(typeId?.ToString() ?? "none")}";

        var result = await GetOrCreateCachedAsync(cacheKey, async (token) =>
        {
            span.SetCacheKey(cacheKey);

            var hash = await Cache.GetOrCreateHashAsync(cacheKey, null, token);

            var request = Client
                .Request()
                .AppendPathSegment("markets")
                .AppendPathSegment(regionId)
                .AppendPathSegment("orders")
                .AppendQueryParam("order_type", orderType.ToString().ToLowerInvariant())
                .AppendQueryParam("page", page)
                .WithIfNoneMatchHeader(hash);

            if (typeId is not null)
            {
                request.AppendQueryParam("type_id", typeId);
            }

            var response = await request.SendAsync(HttpMethod.Get, cancellationToken: token);
            await Cache.SetHashAsync(response, cacheKey, token);
            LogRateLimitHeaders(response);
            try
            {
                var results = await response.GetJsonAsync<IEnumerable<RegionMarketOrder>>();
                return results ?? [];
            }
            catch (Exception ex)
            {
                var body = await response.GetStringAsync();
                Logger.LogError(ex, "Failed to deserialize ListOrdersInRegion response. Body: {ResponseBody}", body);
                throw;
            }
        }, new HybridCacheEntryOptions()
        {
            LocalCacheExpiration = TimeSpan.FromMinutes(5),
            Expiration = TimeSpan.FromMinutes(5)
        });

        return result;
    }

    /// <summary>
    /// Return a list of type IDs that have active orders in the region, for efficient market indexing.
    ///
    /// This route is cached for 10 minutes.
    /// </summary>
    /// <exception cref="EsiDomainException">Page is required to be >= 1</exception>
    public async Task<IEnumerable<long>> ListMarketGroupIdsRelevantToMarketRegion(RegionId regionId, int page = 1)
    {
        using var scope = BeginEsiScope(new Dictionary<string, object>
        {
            ["RegionId"] = regionId.Value,
            ["Page"] = page
        });
        using var span = Observability.Tracer.StartActivity("esi.market.list_group_ids", ActivityKind.Client)
            .SetRegionId(regionId)
            .SetPageQueryNumber(page);

        if (page < 1)
            throw new EsiDomainException($"{nameof(ListMarketGroupIdsRelevantToMarketRegion)} has a requirement for {nameof(page)} to be >= 1");

        var cacheKey = $"market-group-ids-for-region-{regionId}-page-{page}";
        var result = await GetOrCreateCachedAsync(cacheKey, async (token) =>
        {
            span.SetCacheKey(cacheKey);
            var result = await Client
                .Request()
                .AppendPathSegment("markets")
                .AppendPathSegment(regionId)
                .AppendPathSegment("types")
                .GetJsonAsync<IEnumerable<long>>(cancellationToken: token);

            return result ?? [];
        }, new HybridCacheEntryOptions()
        {
            LocalCacheExpiration = TimeSpan.FromMinutes(10),
            Expiration = TimeSpan.FromMinutes(10)
        });

        return result;
    }

    private void LogRateLimitHeaders(IFlurlResponse response)
    {
        // Legacy error rate limiting
        if (response.Headers.TryGetFirst(EsiConstants.ErrorLimitRemainingHeader, out var remaining))
        {
            if (int.TryParse(remaining, out var remainingCount) && remainingCount < 20)
                Logger.LogWarning(EsiEventIds.ErrorLimitApproaching,
                    "ESI error limit approaching: {Remaining} remaining", remaining);
            else
                Logger.LogInformation("ESI error limit remaining: {Remaining}", remaining);
        }
        if (response.Headers.TryGetFirst(EsiConstants.ErrorLimitResetHeader, out var reset))
            Logger.LogDebug("ESI error limit resets in {Reset}s", reset);

        // New token-based rate limiting
        if (response.Headers.TryGetFirst(EsiConstants.RateLimitRemainingHeader, out var tokenRemaining))
        {
            if (int.TryParse(tokenRemaining, out var tokenCount) && tokenCount < 20)
                Logger.LogWarning(EsiEventIds.RateLimitExceeded,
                    "ESI rate limit low: {Remaining} remaining (group: {Group})",
                    tokenRemaining,
                    response.Headers.TryGetFirst(EsiConstants.RateLimitGroupHeader, out var group) ? group : "unknown");
            else
                Logger.LogDebug("ESI rate limit remaining: {Remaining} (group: {Group})",
                    tokenRemaining,
                    response.Headers.TryGetFirst(EsiConstants.RateLimitGroupHeader, out var group2) ? group2 : "unknown");
        }
    }

    private static int ParseTotalPages(IFlurlResponse response)
    {
        if (response.Headers.TryGetFirst("X-Pages", out var pages) && int.TryParse(pages, out var total))
            return total;
        return 1;
    }
}