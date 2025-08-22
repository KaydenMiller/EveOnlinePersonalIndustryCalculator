using System.Text.Json.Serialization;
using EveOnline.Esi.Core.Ids;

namespace EveOnline.Esi.Client.Endpoints.Market.Models;

public class CharacterMarketOrder : MarketOrder
{
    /// <summary>
    /// For buy orders, the amount of ISK in escrow
    /// </summary>
    [JsonPropertyName("escrow")]
    public double Escrow { get; set; }
    
    /// <summary>
    /// Signifies whether the buy/sell order was placed on behalf of a corporation.
    /// </summary>
    [JsonPropertyName("is_corporation")]
    public bool IsCorporation { get; set; }
    
    /// <summary>
    /// ID of the region where order was placed
    /// </summary>
    [JsonPropertyName("region_id")]
    public RegionId RegionId { get; set; }
}