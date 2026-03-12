using EveOnline.Core.Ids;
using EveOnline.Industry.Domain.Aggregates;

namespace EveOnline.Industry.Domain.Repositories;

public interface IIndustryJobRepository
{
    Task<List<IndustryJob>> GetAllJobsAsync(CharacterId? characterId = null);
    Task<List<IndustryJob>> GetActiveJobsAsync(CharacterId? characterId = null);
    Task UpsertJobsAsync(List<IndustryJob> jobs);
    Task DeleteJobsForCharacterAsync(CharacterId characterId);
    Task<List<CharacterBlueprint>> GetBlueprintsAsync(CharacterId? characterId = null);
    Task UpsertBlueprintsAsync(CharacterId characterId, List<CharacterBlueprint> blueprints);
}
