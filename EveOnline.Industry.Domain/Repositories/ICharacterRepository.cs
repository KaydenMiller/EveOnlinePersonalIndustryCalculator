using EveOnline.Core.Ids;
using EveOnline.Industry.Domain.Aggregates;

namespace EveOnline.Industry.Domain.Repositories;

public interface ICharacterRepository
{
    Task<List<Character>> GetCharacters();
    Task<Character?> GetCharacter(CharacterId id);
    Task DeleteCharacter(CharacterId esiCharacterId);
    Task UpsertCharacter(Character character);
}
