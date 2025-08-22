using System.Text.Json.Serialization;

namespace EveOnline.Esi.Client.Endpoints.Skills.Models;

public class GetCharacterSkillsResponse
{
    [JsonPropertyName("skills")]
    public IEnumerable<SkillResponse> Skills { get; set; } = [];

    [JsonPropertyName("total_sp")]
    public long TotalSkillPoints { get; set; }

    [JsonPropertyName("unallocated_sp")]
    public long UnallocatedSkillPoints { get; set; }
}