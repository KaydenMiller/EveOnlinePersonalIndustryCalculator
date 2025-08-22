using System.Text.Json.Serialization;

namespace EveOnline.Esi.Client.Endpoints.Industry.Models;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CostIndexActivityType
{
    [JsonStringEnumMemberName("copying")]
    Copying,
    [JsonStringEnumMemberName("duplicating")]
    Duplicating,
    [JsonStringEnumMemberName("invention")]
    Invention,
    [JsonStringEnumMemberName("manufacturing")]
    Manufacturing,
    [JsonStringEnumMemberName("none")]
    None,
    [JsonStringEnumMemberName("reaction")]
    Reaction,
    [JsonStringEnumMemberName("researching_material_efficiency")]
    ResearchingMaterialEfficiency,
    [JsonStringEnumMemberName("researching_technology")]
    ResearchingTechnology,
    [JsonStringEnumMemberName("researching_time_efficiency")]
    ResearchingTimeEfficiency,
    [JsonStringEnumMemberName("reverse_engineering")]
    ReverseEngineering,
}