using System.Net.Http.Json;
using EveOnline.Esi.Client.Endpoints.Market.Models;
using EveOnline.Esi.Client.Exceptions;
using Flurl;
using Microsoft.Extensions.Logging;

namespace EveOnline.Esi.Client.Endpoints.Market;

public class MarketClient : EsiClientBase
{
    public MarketClient(
        HttpClient client, 
        ILogger<MarketClient> logger) : base(client, logger)
    {
    }

    /// <summary>
    /// List open market orders placed by a character.
    ///
    /// This route is cached for 20 minutes.
    /// </summary>
    public async Task<IEnumerable<CharacterMarketOrder>> ListOpenOrdersFromCharacter(long characterId)
    {
        using var span = Observability.Tracer.StartActivity()
            .SetCharacterId(characterId);

        var endpoint = "/characters"
            .AppendPathSegment(characterId)
            .AppendPathSegment("orders");

        var result = await Client.GetFromJsonAsync<IEnumerable<CharacterMarketOrder>>(endpoint);

        return result ?? [];
    }

    /// <summary>
    /// Get a list of item groups.
    ///
    /// This route expires daily at 11:05 UTC
    /// </summary>
    /// <returns></returns>
    public async Task<IEnumerable<long>> GetItemGroups()
    {
        using var span = Observability.Tracer.StartActivity();

        var endpoint = "/markets"
            .AppendPathSegment("groups");

        var result = await Client.GetFromJsonAsync<IEnumerable<long>>(endpoint);

        return result ?? [];
    }

    /// <summary>
    /// Get information on an item group.
    ///
    /// This route expires daily at 11:05 UTC
    /// </summary>
    public async Task<IEnumerable<MarketGroup>> GetItemGroupInformation(long marketGroupId)
    {
        using var span = Observability.Tracer.StartActivity()
            .SetMarketGroupId(marketGroupId);

        var endpoint = "/markets"
            .AppendPathSegment("groups")
            .AppendPathSegment(marketGroupId);

        var result = await Client.GetFromJsonAsync<IEnumerable<MarketGroup>>(endpoint);

        return result ?? [];
    }

    /// <summary>
    /// Returns a list of prices.
    /// 
    /// This route is cached for an hour.
    /// </summary>
    public async Task<IEnumerable<MarketPriceItem>> ListMarketPrices()
    {
        using var span = Observability.Tracer.StartActivity();

        var endpoint = "/markets/prices";

        var result = await Client.GetFromJsonAsync<IEnumerable<MarketPriceItem>>(endpoint);

        return result ?? [];
    }
    
    /// <summary>
    /// Returns all orders in a structure.
    ///
    /// This route is cached for 5 minutes.
    /// </summary>
    /// <param name="structureId">The ESI id of the structure you wish to query</param>
    /// <exception cref="EsiDomainException">Page is required to be >= 1</exception>
    public async Task<IEnumerable<MarketOrder>> ListStructureOrders(long structureId, int page = 1)
    {
        using var span = Observability.Tracer.StartActivity()
            .SetStructureId(structureId)
            .SetPageQueryNumber(page);

        if (page < 1)
            throw new EsiDomainException($"{nameof(ListStructureOrders)} has a requirement for {nameof(page)} to be >= 1");

        var endpoint = "/markets/structure"
            .AppendPathSegment(structureId)
            .AppendQueryParam(page);
        
        var result =
            await Client.GetFromJsonAsync<IEnumerable<MarketOrder>>(endpoint);

        return result ?? [];
    }

    /// <summary>
    /// Return a list of historical market statistics for the specified type in a region.
    /// 
    /// This route expires daily at 11:05 UTC
    /// </summary>
    public async Task<IEnumerable<HistoricalMarketStatistic>> ListHistoricalMarketStatisticsInRegion(long regionId, long marketGroupId)
    {
        using var span = Observability.Tracer.StartActivity()
            .SetRegionId(regionId)
            .SetMarketGroupId(marketGroupId);

        var endpoint = "/markets"
            .AppendPathSegment(regionId)
            .AppendPathSegment("history")
            .AppendQueryParam(marketGroupId);

        var result = await Client.GetFromJsonAsync<IEnumerable<HistoricalMarketStatistic>>(endpoint);

        return result ?? [];
    }

    /// <summary>
    /// Return a list of orders in a region.
    ///
    /// This route is cached for 5 minutes.
    /// </summary>
    /// <exception cref="EsiDomainException">Page is required to be >= 1</exception>
    public async Task<IEnumerable<RegionMarketOrder>> ListOrdersInRegion(long regionId, OrderType orderType, int page)
    {
        using var span = Observability.Tracer.StartActivity()
            .SetRegionId(regionId)
            .SetOrderType(orderType)
            .SetPageQueryNumber(page);
        
        if (page < 1)
            throw new EsiDomainException($"{nameof(ListOrdersInRegion)} has a requirement for {nameof(page)} to be >= 1");

        var endpoint = "/markets"
            .AppendPathSegment(regionId)
            .AppendPathSegment("orders");

        var results = await Client.GetFromJsonAsync<IEnumerable<RegionMarketOrder>>(endpoint);

        return results ?? [];
    }

    /// <summary>
    /// Return a list of type IDs that have active orders in the region, for efficient market indexing.
    ///
    /// This route is cached for 10 minutes.
    /// </summary>
    /// <exception cref="EsiDomainException">Page is required to be >= 1</exception>
    public async Task<IEnumerable<long>> ListMarketGroupIdsRelevantToMarketRegion(long regionId, int page = 1)
    {
        using var span = Observability.Tracer.StartActivity()
            .SetRegionId(regionId)
            .SetPageQueryNumber(page);
        
        if (page < 1)
            throw new EsiDomainException($"{nameof(ListMarketGroupIdsRelevantToMarketRegion)} has a requirement for {nameof(page)} to be >= 1");

        var endpoint = "/markets"
            .AppendPathSegment(regionId)
            .AppendPathSegment("types");

        var result = await Client.GetFromJsonAsync<IEnumerable<long>>(endpoint);

        return result ?? [];
    }
}