using System.Text.Json.Serialization;

namespace EveOnline.Esi.Client.Endpoints.Universe.Models;

public class EsiTypeInfo
{
    [JsonPropertyName("type_id")]
    public int TypeId { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("group_id")]
    public int GroupId { get; set; }

    [JsonPropertyName("market_group_id")]
    public int? MarketGroupId { get; set; }

    [JsonPropertyName("volume")]
    public double? Volume { get; set; }

    [JsonPropertyName("packaged_volume")]
    public double? PackagedVolume { get; set; }

    [JsonPropertyName("published")]
    public bool Published { get; set; }
}
