using System.Text.Json.Serialization;
using EveOnline.Esi.Core.Ids;

namespace EveOnline.Esi.Client.Endpoints.Industry.Models;

public class CostIndex
{
    [JsonPropertyName("cost_indices")]
    public IEnumerable<CostIndexActivity> CostIndices { get; set; } = [];

    [JsonPropertyName("solar_system_id")]
    public SolarSystemId SolarSystemId { get; set; }
}

public class CostIndexActivity
{
    [JsonPropertyName("activity")]
    public CostIndexActivityType Activity { get; set; }

    [JsonPropertyName("cost_index")]
    public double IndexValue { get; set; }
}