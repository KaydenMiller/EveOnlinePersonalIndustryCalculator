using EveOnline.Core.Ids;
using EveOnline.Industry.Domain.Aggregates;

namespace EveOnline.Industry.Domain.Repositories;

public interface ISkillRepository
{
    Task<List<CharacterSkill>> GetSkillsAsync(CharacterId characterId);
    Task<(long TotalSp, long UnallocatedSp)> GetSkillSummaryAsync(CharacterId characterId);
    Task UpsertSkillsAsync(CharacterId characterId, List<CharacterSkill> skills, long totalSp, long unallocatedSp);
}
