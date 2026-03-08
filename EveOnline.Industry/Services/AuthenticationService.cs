using System;
using System.Threading;
using System.Threading.Tasks;
using EveOnline.Core.Ids;
using EveOnline.Industry.Authentication;
using EveOnline.Industry.Domain.Aggregates;
using EveOnline.Industry.Infrastructure.Local.Persistance;
using Microsoft.Extensions.Options;
using NodaTime;

namespace EveOnline.Industry.Services;

public class AuthenticationService
{
    private readonly CharacterRepository _characterRepository;
    private readonly IBrowserLauncher _browserLauncher;
    private readonly EveOnlineAuthOptions _authOptions;

    public AuthenticationService(
        CharacterRepository characterRepository,
        IBrowserLauncher browserLauncher,
        IOptions<EveOnlineAuthOptions> authOptions)
    {
        _characterRepository = characterRepository;
        _browserLauncher = browserLauncher;
        _authOptions = authOptions.Value;
    }

    public async Task<AuthenticationResult?> Authenticate(CancellationToken cancellationToken = default)
    {
        using var auth = new AuthorizationServer(_browserLauncher, _authOptions.ClientId, _authOptions.Scopes);
        var tokenResponse = await auth.Authorize(cancellationToken);
        if (tokenResponse is null)
            return null;

        var tokenData = TokenParser.Parse(tokenResponse.AccessToken);

        await StoreAuthenticatedUser(tokenData, tokenResponse);

        return new AuthenticationResult(tokenData.Name, tokenData.CharacterId);
    }

    private async Task StoreAuthenticatedUser(TokenData tokenData, TokenResponse tokenResponse)
    {
        var character = new Character(Guid.CreateVersion7())
        {
            Name = tokenData.Name,
            EsiCharacterId = tokenData.CharacterId,
            AuthToken = new AuthToken()
            {
                ExpiresAt = Instant.FromUnixTimeSeconds(tokenData.ExpiresAt),
                IssuedAt = Instant.FromUnixTimeSeconds(tokenData.IssuedAt),
                AccessToken = tokenResponse.AccessToken,
                RefreshToken = tokenResponse.RefreshToken
            }
        };

        await _characterRepository.UpsertCharacter(character);
    }
}

public record AuthenticationResult(string Name, CharacterId CharacterId);
