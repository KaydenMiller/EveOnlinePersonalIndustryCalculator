using System.Text.Json.Serialization;
using EveOnline.Esi.Core.Ids;

namespace EveOnline.Esi.Client.Endpoints.Market.Models;

public class RegionMarketOrder : MarketOrder
{
    /// <summary>
    /// The solar system this order was placed.
    /// </summary>
    [JsonPropertyName("system_id")]
    public SolarSystemId SystemId { get; set; }
}