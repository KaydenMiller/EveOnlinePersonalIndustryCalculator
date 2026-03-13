using System.ComponentModel.DataAnnotations.Schema;
using EveOnline.Core.Ids;

namespace EveOnline.Industry.Domain.Aggregates;

[Table("character_skills")]
public class CharacterSkill
{
    [Column("character_id")]
    public CharacterId CharacterId { get; set; }

    [Column("skill_id")]
    public int SkillId { get; set; }

    [Column("skill_name")]
    public string SkillName { get; set; } = "";

    [Column("group_name")]
    public string GroupName { get; set; } = "";

    [Column("group_id")]
    public int GroupId { get; set; }

    [Column("active_skill_level")]
    public int ActiveSkillLevel { get; set; }

    [Column("trained_skill_level")]
    public int TrainedSkillLevel { get; set; }

    [Column("skillpoints_in_skill")]
    public long SkillpointsInSkill { get; set; }
}
