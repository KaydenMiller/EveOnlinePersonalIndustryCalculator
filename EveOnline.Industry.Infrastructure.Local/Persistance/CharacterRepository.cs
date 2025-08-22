using EveOnline.Esi.Core.Ids;
using EveOnline.Industry.Domain.Aggregates;
using Microsoft.EntityFrameworkCore;

namespace EveOnline.Industry.Infrastructure.Local.Persistance;

public class CharacterRepository
{
    private readonly LocalDbContext _dbContext;

    public CharacterRepository(
        LocalDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<Character>> GetCharacters()
    {
        return _dbContext.Characters.ToListAsync();
    }

    public Task<Character?> GetCharacter(CharacterId id)
    {
        var character = _dbContext.Characters.SingleOrDefaultAsync(x => x.EsiCharacterId == id);
        return character;
    }

    public Task UpsertCharacter(Character character)
    {
        var existingCharacter =
            _dbContext.Characters.SingleOrDefault(x => x.EsiCharacterId == character.EsiCharacterId);

        if (existingCharacter is not null)
        {
            // the character and associated user already exists
            existingCharacter.UpdateTokens(
                character.AssociatedUser.IssuedAt,
                character.AssociatedUser.ExpiresAt,
                character.AssociatedUser.AccessToken,
                character.AssociatedUser.RefreshToken);
        }
        else
        {
            _dbContext.Characters.Add(character);
        }

        return _dbContext.SaveChangesAsync();
    }
}