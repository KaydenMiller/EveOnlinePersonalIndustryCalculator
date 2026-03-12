using System.Text.Json.Serialization;

namespace EveOnline.Esi.Client.Endpoints.Industry.Models;

public class EsiBlueprint
{
    [JsonPropertyName("item_id")]
    public long ItemId { get; set; }

    [JsonPropertyName("type_id")]
    public int TypeId { get; set; }

    [JsonPropertyName("location_id")]
    public long LocationId { get; set; }

    [JsonPropertyName("location_flag")]
    public string LocationFlag { get; set; } = "";

    [JsonPropertyName("material_efficiency")]
    public int MaterialEfficiency { get; set; }

    [JsonPropertyName("time_efficiency")]
    public int TimeEfficiency { get; set; }

    /// <summary>
    /// -1 for BPC, -2 for BPO, positive for stacked BPCs
    /// </summary>
    [JsonPropertyName("quantity")]
    public int Quantity { get; set; }

    [JsonPropertyName("runs")]
    public int Runs { get; set; }
}
