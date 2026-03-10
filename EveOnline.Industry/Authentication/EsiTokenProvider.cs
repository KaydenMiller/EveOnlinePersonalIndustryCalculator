using System;
using System.Threading;
using System.Threading.Tasks;
using EveOnline.Industry.Infrastructure.Local;
using EveOnline.Industry.Infrastructure.Local.Persistance;
using Flurl.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NodaTime;

namespace EveOnline.Industry.Authentication;

public class EsiTokenProvider : ITokenProvider
{
    private readonly IServiceProvider _serviceProvider;
    private readonly string _clientId;
    private readonly SemaphoreSlim _semaphore = new(1, 1);
    private string? _cachedToken;
    private Instant _tokenExpiry = Instant.MinValue;

    public EsiTokenProvider(IServiceProvider serviceProvider, IOptions<EveOnlineAuthOptions> authOptions)
    {
        _serviceProvider = serviceProvider;
        _clientId = authOptions.Value.ClientId;
    }

    public void ClearCache()
    {
        _cachedToken = null;
        _tokenExpiry = Instant.MinValue;
    }

    public async Task<string?> GetAccessTokenAsync(CancellationToken cancellationToken = default)
    {
        var now = SystemClock.Instance.GetCurrentInstant();

        // Return cached token if still valid (with 60-second buffer)
        if (_cachedToken is not null && now < _tokenExpiry - Duration.FromSeconds(60))
            return _cachedToken;

        await _semaphore.WaitAsync(cancellationToken);
        try
        {
            // Double-check after acquiring lock
            now = SystemClock.Instance.GetCurrentInstant();
            if (_cachedToken is not null && now < _tokenExpiry - Duration.FromSeconds(60))
                return _cachedToken;

            using var scope = _serviceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LocalDbContext>();
            var character = await dbContext.Characters
                .Include(c => c.AuthToken)
                .FirstOrDefaultAsync(cancellationToken);

            if (character is null)
                return null;

            var authToken = character.AuthToken;

            // If token is still valid, cache and return it
            if (now < authToken.ExpiresAt - Duration.FromSeconds(60))
            {
                _cachedToken = authToken.AccessToken;
                _tokenExpiry = authToken.ExpiresAt;
                return _cachedToken;
            }

            // Token expired — refresh it
            var refreshResponse = await "https://login.eveonline.com/v2/oauth/token"
                .PostUrlEncodedAsync(new
                {
                    grant_type = "refresh_token",
                    refresh_token = authToken.RefreshToken,
                    client_id = _clientId
                }, cancellationToken: cancellationToken);

            var tokenResponse = await refreshResponse.GetJsonAsync<TokenResponse>();
            var tokenData = TokenParser.Parse(tokenResponse.AccessToken);

            // Update database
            character.UpdateTokens(
                Instant.FromUnixTimeSeconds(tokenData.IssuedAt),
                Instant.FromUnixTimeSeconds(tokenData.ExpiresAt),
                tokenResponse.AccessToken,
                tokenResponse.RefreshToken);

            await dbContext.SaveChangesAsync(cancellationToken);

            // Cache the new token
            _cachedToken = tokenResponse.AccessToken;
            _tokenExpiry = Instant.FromUnixTimeSeconds(tokenData.ExpiresAt);

            return _cachedToken;
        }
        finally
        {
            _semaphore.Release();
        }
    }
}
