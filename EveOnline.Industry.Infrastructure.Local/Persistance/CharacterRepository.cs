using EveOnline.Core.Ids;
using EveOnline.Industry.Domain.Aggregates;
using EveOnline.Industry.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EveOnline.Industry.Infrastructure.Local.Persistance;

public class CharacterRepository : ICharacterRepository
{
    private readonly IServiceProvider _serviceProvider;

    public CharacterRepository(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public async Task<List<Character>> GetCharacters()
    {
        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LocalDbContext>();
        return await db.Characters.AsNoTracking().Include(x => x.AuthToken).ToListAsync();
    }

    public async Task<Character?> GetCharacter(CharacterId id)
    {
        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LocalDbContext>();
        return await db.Characters.AsNoTracking().SingleOrDefaultAsync(x => x.EsiCharacterId == id);
    }

    public async Task DeleteCharacter(CharacterId esiCharacterId)
    {
        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LocalDbContext>();

        var character = await db.Characters
            .Include(x => x.AuthToken)
            .SingleOrDefaultAsync(x => x.EsiCharacterId == esiCharacterId);

        if (character is not null)
        {
            db.Characters.Remove(character);
            await db.SaveChangesAsync();
        }
    }

    public async Task UpsertCharacter(Character character)
    {
        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LocalDbContext>();

        var existingCharacter = await db.Characters
            .Include(x => x.AuthToken)
            .SingleOrDefaultAsync(x => x.EsiCharacterId == character.EsiCharacterId);

        if (existingCharacter is not null)
        {
            existingCharacter.UpdateTokens(
                character.AuthToken.IssuedAt,
                character.AuthToken.ExpiresAt,
                character.AuthToken.AccessToken,
                character.AuthToken.RefreshToken);
        }
        else
        {
            db.Characters.Add(character);
        }

        await db.SaveChangesAsync();
    }
}
