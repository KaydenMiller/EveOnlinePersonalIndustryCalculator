using System;
using System.Threading;
using System.Threading.Tasks;
using EveOnline.Core.Ids;
using EveOnline.Industry.Authentication;
using Serilog.Core;
using Serilog.Events;

namespace EveOnline.Industry.Observability;

/// <summary>
/// A deferred reference to ITokenProvider that can be created before DI is built,
/// then populated after the service provider is available.
/// Also implements ITokenProvider so it can be passed to UserContextEnricher.
/// </summary>
public class TokenProviderReference : ITokenProvider
{
    private ITokenProvider? _inner;

    public void SetProvider(ITokenProvider provider) => _inner = provider;

    public CharacterId? ActiveCharacterId => _inner?.ActiveCharacterId;
    public Task<string?> GetAccessTokenAsync(CancellationToken cancellationToken = default)
        => _inner?.GetAccessTokenAsync(cancellationToken) ?? Task.FromResult<string?>(null);
    public void ClearCache() => _inner?.ClearCache();
    public void SetActiveCharacter(CharacterId characterId) => _inner?.SetActiveCharacter(characterId);
    public void ResetActiveCharacter() => _inner?.ResetActiveCharacter();
}

/// <summary>
/// Serilog ILogEventEnricher that enriches every log entry with the active character context.
/// Reads from ITokenProvider.ActiveCharacterId to resolve the current user.
/// </summary>
public class UserContextEnricher : ILogEventEnricher
{
    private readonly ITokenProvider _tokenProvider;
    private Func<string?>? _characterNameResolver;

    public UserContextEnricher(ITokenProvider tokenProvider)
    {
        _tokenProvider = tokenProvider;
    }

    /// <summary>
    /// Sets a resolver function for the active character name.
    /// This is set after MainViewModel is created, since character names
    /// are resolved there.
    /// </summary>
    public void SetCharacterNameResolver(Func<string?> resolver)
    {
        _characterNameResolver = resolver;
    }

    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        var activeCharId = _tokenProvider.ActiveCharacterId;
        if (activeCharId.HasValue)
        {
            logEvent.AddPropertyIfAbsent(
                propertyFactory.CreateProperty("ActiveCharacterId", activeCharId.Value.Value));

            var name = _characterNameResolver?.Invoke();
            if (name is not null)
            {
                logEvent.AddPropertyIfAbsent(
                    propertyFactory.CreateProperty("ActiveCharacterName", name));
            }
        }
    }
}
