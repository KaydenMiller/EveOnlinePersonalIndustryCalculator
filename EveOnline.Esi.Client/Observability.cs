using System.Diagnostics;
using System.Reflection;
using EveOnline.Esi.Client.Endpoints.Market.Models;
using EveOnline.Core.Ids;

namespace EveOnline.Esi.Client;

public static class Observability
{
    private static readonly Assembly Assembly = Assembly.GetExecutingAssembly();
    private static readonly string ApplicationName = Assembly.GetName().Name ?? "EveOnline.Esi.Client";
    private static readonly string ApplicationVersion = Assembly.GetName().Version?.ToString() ?? "unknown";

    public static readonly ActivitySource Tracer = new(ApplicationName, ApplicationVersion);
}

public static class SpanExtensions
{
    public static Activity? SetCacheKey(this Activity? span, string cacheKey)
    {
        span?.SetTag("cache.key", cacheKey);
        return span;
    }

    public static Activity? SetCharacterId(this Activity? span, CharacterId id)
    {
        span?.SetTag("character.id", id.ToString());
        return span;
    }

    public static Activity? SetStructureId(this Activity? span, StructureId id)
    {
        span?.SetTag("structure.id", id.ToString());
        return span;
    }

    public static Activity? SetRegionId(this Activity? span, RegionId id)
    {
        span?.SetTag("region.id", id.ToString());
        return span;
    }

    public static Activity? SetTypeId(this Activity? span, TypeId id)
    {
        span?.SetTag("type.id", id.ToString());
        return span;
    }

    public static Activity? SetItemId(this Activity? span, ItemId id)
    {
        span?.SetTag("item.id", id.ToString());
        return span;
    }

    public static Activity? SetMarketGroupId(this Activity? span, MarketGroupId id)
    {
        span?.SetTag("market_group.id", id.ToString());
        return span;
    }

    public static Activity? SetPageQueryNumber(this Activity? span, int page)
    {
        span?.SetTag("esi.page", page);
        return span;
    }

    public static Activity? SetOrderType(this Activity? span, OrderType orderType)
    {
        span?.SetTag("order.type", orderType.ToString());
        return span;
    }
}