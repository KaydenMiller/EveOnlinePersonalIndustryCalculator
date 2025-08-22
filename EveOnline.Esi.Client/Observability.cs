using System.Diagnostics;
using System.Reflection;
using EveOnline.Esi.Client.Endpoints.Market.Models;

namespace EveOnline.Esi.Client;

internal static class Observability
{
    private static readonly Assembly Assembly = Assembly.GetExecutingAssembly();
    private static readonly string ApplicationName = Assembly.GetName().Name ?? "EveOnline.Esi.Client";
    private static readonly string ApplicationVersion = Assembly.GetName().Version?.ToString() ?? "unknown";

    public static readonly ActivitySource Tracer = new(ApplicationName, ApplicationVersion);
}

public static class SpanExtensions
{
    public static Activity? SetCharacterId(this Activity? span, long id)
    {
        span?.SetTag("CharacterId", id);
        return span;
    }
    
    public static Activity? SetStructureId(this Activity? span, long id)
    {
        span?.SetTag("StructureId", id);
        return span;
    }
    
    public static Activity? SetRegionId(this Activity? span, long id)
    {
        span?.SetTag("RegionId", id);
        return span;
    }
    
    public static Activity? SetTypeId(this Activity? span, long id)
    {
        span?.SetTag("TypeId", id);
        return span;
    }
    
    public static Activity? SetItemId(this Activity? span, long id)
    {
        span?.SetTag("ItemId", id);
        return span;
    }
    
    public static Activity? SetMarketGroupId(this Activity? span, long id)
    {
        span?.SetTag("MarketGroupId", id);
        return span;
    }
    
    public static Activity? SetPageQueryNumber(this Activity? span, int page)
    {
        span?.SetTag("PageQueryNumber", page);
        return span;
    }
    
    public static Activity? SetOrderType(this Activity? span, OrderType orderType)
    {
        span?.SetTag("OrderType", orderType.ToString());
        return span;
    }
}