using System.Diagnostics;
using EveOnline.Core.Ids;
using EveOnline.Industry.Domain.Aggregates;
using EveOnline.Industry.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace EveOnline.Industry.Infrastructure.Local.Persistance;

public class CharacterRepository : ICharacterRepository
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<CharacterRepository> _logger;

    public CharacterRepository(IServiceProvider serviceProvider, ILogger<CharacterRepository> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task<List<Character>> GetCharacters()
    {
        using var span = InfraObservability.Tracer.StartActivity("db.character.get_all", ActivityKind.Internal);
        _logger.LogDebug("Getting all characters");
        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LocalDbContext>();
        return await db.Characters.AsNoTracking().Include(x => x.AuthToken).ToListAsync();
    }

    public async Task<Character?> GetCharacter(CharacterId id)
    {
        using var span = InfraObservability.Tracer.StartActivity("db.character.get", ActivityKind.Internal);
        span?.SetTag("character.id", id.Value);
        _logger.LogDebug("Getting character {CharacterId}", id.Value);
        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LocalDbContext>();
        return await db.Characters.AsNoTracking().SingleOrDefaultAsync(x => x.EsiCharacterId == id);
    }

    public async Task DeleteCharacter(CharacterId esiCharacterId)
    {
        using var span = InfraObservability.Tracer.StartActivity("db.character.delete", ActivityKind.Internal);
        span?.SetTag("character.id", esiCharacterId.Value);
        _logger.LogInformation("Deleting character {CharacterId}", esiCharacterId.Value);
        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LocalDbContext>();

        var character = await db.Characters
            .Include(x => x.AuthToken)
            .SingleOrDefaultAsync(x => x.EsiCharacterId == esiCharacterId);

        if (character is not null)
        {
            db.Characters.Remove(character);
            await db.SaveChangesAsync();
            _logger.LogInformation("Character {CharacterId} deleted", esiCharacterId.Value);
        }
    }

    public async Task UpsertCharacter(Character character)
    {
        using var span = InfraObservability.Tracer.StartActivity("db.character.upsert", ActivityKind.Internal);
        span?.SetTag("character.id", character.EsiCharacterId.Value);
        _logger.LogInformation("Upserting character {CharacterId} ({CharacterName})", character.EsiCharacterId.Value, character.Name);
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
