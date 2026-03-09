using System.Text.Json.Serialization;

namespace EveOnline.Esi.Client.Endpoints.Universe.Models;

public class StructureInfo
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("solar_system_id")]
    public long SolarSystemId { get; set; }
}
