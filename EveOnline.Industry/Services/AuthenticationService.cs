using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using EveOnline.Esi.Client;
using EveOnline.Industry.Authentication;
using EveOnline.Industry.Domain.Aggregates;
using EveOnline.Industry.Infrastructure.Local;
using EveOnline.Industry.Infrastructure.Local.Persistance;
using NodaTime;

namespace EveOnline.Industry.Services;

public class AuthenticationService
{
    private readonly CharacterRepository _characterRepository;
    private readonly EsiClient _client;

    public AuthenticationService(
        CharacterRepository characterRepository,
        EsiClient client)
    {
        _characterRepository = characterRepository;
        _client = client;
    }
    
    public async Task Authenticate(TopLevel topLevel)
    {
        var clientId = "f6e7500f39c14a8693afbc61b7a32e5f";
        var auth = new AuthorizationServer(topLevel, clientId);
        var tokenResponse = await auth.Authorize();
        var tokenData = TokenParser.Parse(tokenResponse!.AccessToken);

        await StoreAuthenticatedUser(tokenData, tokenResponse);
    }

    public async Task StoreAuthenticatedUser(TokenData tokenData, TokenResponse tokenResponse)
    {
        var character = new Character()
        {
            Name = tokenData.Name,
            EsiCharacterId = tokenData.CharacterId,
            AssociatedUser = new User()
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