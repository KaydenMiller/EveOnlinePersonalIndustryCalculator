using System;
using System.Threading;
using System.Threading.Tasks;
using EveOnline.Core.Ids;
using EveOnline.Industry.Authentication;
using EveOnline.Industry.Domain.Aggregates;
using EveOnline.Industry.Infrastructure.Local.Persistance;
using Flurl.Http;
using Microsoft.Extensions.Options;
using NodaTime;

namespace EveOnline.Industry.Services;

public class AuthenticationService
{
    private readonly CharacterRepository _characterRepository;
    private readonly IBrowserLauncher _browserLauncher;
    private readonly ITokenProvider _tokenProvider;
    private readonly EveOnlineAuthOptions _authOptions;

    public AuthenticationService(
        CharacterRepository characterRepository,
        IBrowserLauncher browserLauncher,
        ITokenProvider tokenProvider,
        IOptions<EveOnlineAuthOptions> authOptions)
    {
        _characterRepository = characterRepository;
        _browserLauncher = browserLauncher;
        _tokenProvider = tokenProvider;
        _authOptions = authOptions.Value;
    }

    public async Task Logout(CharacterId esiCharacterId)
    {
        _tokenProvider.ClearCache();
        await _characterRepository.DeleteCharacter(esiCharacterId);
    }

    public async Task<AuthenticationResult?> TryRestoreSession(CancellationToken cancellationToken = default)
    {
        var characters = await _characterRepository.GetCharacters();
        if (characters.Count == 0)
            return null;

        var character = characters[0];
        var authToken = character.AuthToken;
        if (authToken is null)
            return null;

        var now = SystemClock.Instance.GetCurrentInstant();

        // Access token still valid
        if (now < authToken.ExpiresAt - Duration.FromSeconds(60))
            return new AuthenticationResult(character.Name, character.EsiCharacterId);

        // Try refresh
        if (string.IsNullOrEmpty(authToken.RefreshToken))
            return null;

        try
        {
            var refreshResponse = await "https://login.eveonline.com/v2/oauth/token"
                .PostUrlEncodedAsync(new
                {
                    grant_type = "refresh_token",
                    refresh_token = authToken.RefreshToken,
                    client_id = _authOptions.ClientId
                }, cancellationToken: cancellationToken);

            var tokenResponse = await refreshResponse.GetJsonAsync<TokenResponse>();
            var tokenData = TokenParser.Parse(tokenResponse.AccessToken);

            await StoreAuthenticatedUser(tokenData, tokenResponse);

            return new AuthenticationResult(tokenData.Name, tokenData.CharacterId);
        }
        catch
        {
            // Refresh failed — user must log in again
            return null;
        }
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
