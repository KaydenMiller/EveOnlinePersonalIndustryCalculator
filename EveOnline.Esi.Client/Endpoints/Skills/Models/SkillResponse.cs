using System.Text.Json.Serialization;
using EveOnline.Esi.Core.Ids;

namespace EveOnline.Esi.Client.Endpoints.Skills.Models;

public class SkillResponse
{
    [JsonPropertyName("skill_id")]
    public SkillId SkillId { get; set; }
    
    [JsonPropertyName("active_skill_level")]
    public long ActiveSkillLevel { get; set; }
    
    [JsonPropertyName("skillpoints_in_skill")]
    public long SkillPointsInSkill { get; set; }
    
    [JsonPropertyName("trained_skill_level")]
    public long TrainedSkillLevel { get; set; }
}
