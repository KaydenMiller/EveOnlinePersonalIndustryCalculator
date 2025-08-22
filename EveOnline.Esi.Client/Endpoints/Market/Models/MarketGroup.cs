using System.Text.Json.Serialization;
using EveOnline.Esi.Core.Ids;

namespace EveOnline.Esi.Client.Endpoints.Market.Models;

public class MarketGroup
{
    [JsonPropertyName("description")]
    public string Description { get; set; }

    [JsonPropertyName("market_group_id")]
    public MarketGroupId MarketGroupId { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; }

    [JsonPropertyName("parent_group_id")]
    public MarketGroupId ParentGroupId { get; set; }

    [JsonPropertyName("types")]
    public IEnumerable<MarketGroupId> MarketGroupIds { get; set; }
}