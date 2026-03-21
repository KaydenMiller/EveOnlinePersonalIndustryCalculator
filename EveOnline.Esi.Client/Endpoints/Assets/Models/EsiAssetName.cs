using System.Text.Json.Serialization;

namespace EveOnline.Esi.Client.Endpoints.Assets.Models;

public class EsiAssetName
{
    [JsonPropertyName("item_id")]
    public long ItemId { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";
}
