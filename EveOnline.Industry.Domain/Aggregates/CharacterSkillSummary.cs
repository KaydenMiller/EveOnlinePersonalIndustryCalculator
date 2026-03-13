using System.ComponentModel.DataAnnotations.Schema;
using EveOnline.Core.Ids;

namespace EveOnline.Industry.Domain.Aggregates;

[Table("character_skill_summaries")]
public class CharacterSkillSummary
{
    [Column("character_id")]
    public CharacterId CharacterId { get; set; }

    [Column("total_sp")]
    public long TotalSp { get; set; }

    [Column("unallocated_sp")]
    public long UnallocatedSp { get; set; }

    [Column("synced_at")]
    public string SyncedAt { get; set; } = "";
}
