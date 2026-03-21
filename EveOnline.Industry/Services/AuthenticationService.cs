using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using EveOnline.Core.Ids;
using EveOnline.Industry.Authentication;
using EveOnline.Industry.Domain.Aggregates;
using EveOnline.Industry.Domain.Repositories;
using EveOnline.Industry.Observability;
using Flurl.Http;
using Microsoft.Extensions.Options;
using NodaTime;

namespace EveOnline.Industry.Services;

public class AuthenticationService
{
    private readonly ICharacterRepository _characterRepository;
    private readonly IBrowserLauncher _browserLauncher;
    private readonly ITokenProvider _tokenProvider;
    private readonly EveOnlineAuthOptions _authOptions;

    public AuthenticationService(
        ICharacterRepository characterRepository,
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
        _tokenProvider.ResetActiveCharacter();
        await _characterRepository.DeleteCharacter(esiCharacterId);
    }

    /// <summary>
    /// Attempts to restore all previously authenticated characters.
    /// Returns a list of authentication results (one per character with valid tokens).
    /// </summary>
    public async Task<List<AuthenticationResult>> TryRestoreAllSessions(CancellationToken cancellationToken = default)
    {
        using var span = AppObservability.Tracer.StartActivity("auth.restore_sessions", ActivityKind.Internal);

        var results = new List<AuthenticationResult>();
        var characters = await _characterRepository.GetCharacters();

        foreach (var character in characters)
        {
            var authToken = character.AuthToken;
            if (authToken is null) continue;

            var now = SystemClock.Instance.GetCurrentInstant();

            // Access token still valid
            if (now < authToken.ExpiresAt - Duration.FromSeconds(60))
            {
                results.Add(new AuthenticationResult(character.Name, character.EsiCharacterId));
                continue;
            }

            // Try refresh
            if (string.IsNullOrEmpty(authToken.RefreshToken)) continue;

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
                results.Add(new AuthenticationResult(tokenData.Name, tokenData.CharacterId));
            }
            catch
            {
                // Refresh failed for this character — skip it
            }
        }

        return results;
    }

    /// <summary>
    /// Backwards-compatible: restores just the first session.
    /// </summary>
    public async Task<AuthenticationResult?> TryRestoreSession(CancellationToken cancellationToken = default)
    {
        var results = await TryRestoreAllSessions(cancellationToken);
        return results.Count > 0 ? results[0] : null;
    }

    public async Task<AuthenticationResult?> Authenticate(CancellationToken cancellationToken = default)
    {
        using var span = AppObservability.Tracer.StartActivity("auth.authenticate", ActivityKind.Internal);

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
