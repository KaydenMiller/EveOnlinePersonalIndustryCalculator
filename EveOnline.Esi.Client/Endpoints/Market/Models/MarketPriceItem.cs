using System.Text.Json.Serialization;
using EveOnline.Esi.Core.Ids;

namespace EveOnline.Esi.Client.Endpoints.Market.Models;

public class MarketPriceItem
{
    [JsonPropertyName("adjusted_price")]
    public double AdjustedPrice { get; set; }

    [JsonPropertyName("average_price")]
    public double AveragePrice { get; set; }

    [JsonPropertyName("type_id")]
    public MarketGroupId MarketGroupId { get; set; }
}