using System.Text.Json.Serialization;

namespace EveOnline.Esi.Client.Endpoints.Assets.Models;

public class EsiAsset
{
    [JsonPropertyName("item_id")]
    public long ItemId { get; set; }

    [JsonPropertyName("type_id")]
    public int TypeId { get; set; }

    [JsonPropertyName("location_id")]
    public long LocationId { get; set; }

    [JsonPropertyName("location_flag")]
    public string LocationFlag { get; set; } = "";

    [JsonPropertyName("location_type")]
    public string LocationType { get; set; } = "";

    [JsonPropertyName("quantity")]
    public int Quantity { get; set; }

    [JsonPropertyName("is_singleton")]
    public bool IsSingleton { get; set; }
}
