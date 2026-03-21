using System.Diagnostics;
using System.Net.Http.Json;
using EveOnline.Esi.Client.Endpoints.Wallet.Models;
using EveOnline.Core.Ids;
using Flurl;
using Flurl.Http;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Logging;

namespace EveOnline.Esi.Client.Endpoints.Wallet;

public class WalletClient : EsiClientBase
{
    public WalletClient(
        IHttpClientFactory clientFactory,
        HybridCache cache,
        ILogger<WalletClient> logger) : base(clientFactory, cache, logger)
    {
    }

    /// <summary>
    /// Returns a character's wallet balance
    ///
    /// This route is cached for 2 minutes.
    /// </summary>
    /// <param name="characterId"></param>
    public async Task<long> GetCharacterWalletBalance(CharacterId characterId)
    {
        using var scope = BeginEsiScope(new Dictionary<string, object>
        {
            ["CharacterId"] = characterId.Value
        });
        using var span = Observability.Tracer.StartActivity("esi.character.get_wallet_balance", ActivityKind.Client)
            .SetCharacterId(characterId);

        var cacheKey = $"character-{characterId}-wallet-balance";
        var result = await GetOrCreateCachedAsync(cacheKey, async (token) =>
        {
            span.SetCacheKey(cacheKey);

            var hash = await Cache.GetOrCreateHashAsync(cacheKey, null, token);
            var response = await Client
                .Request()
                .AppendPathSegment("/characters")
                .AppendPathSegment(characterId)
                .AppendPathSegment("wallet")
                .WithIfNoneMatchHeader(hash)
                .GetAsync(cancellationToken: token);
            _ = await Cache.GetOrCreateHashAsync(response, cacheKey, token);
            var result = await response.GetJsonAsync<long>();

            return result;
        }, new HybridCacheEntryOptions()
        {
            LocalCacheExpiration = TimeSpan.FromMinutes(2),
            Expiration = TimeSpan.FromMinutes(2)
        });

        return result;
    }

    /// <summary>
    /// Retrieve the given character's wallet journal going 30 days back
    /// 
    /// This route is cached for an hour.
    /// </summary>
    /// <param name="characterId"></param>
    public async Task<IEnumerable<WalletJournalEntry>> GetCharacterWalletJournal(CharacterId characterId)
    {
        using var scope = BeginEsiScope(new Dictionary<string, object>
        {
            ["CharacterId"] = characterId.Value
        });
        using var span = Observability.Tracer.StartActivity("esi.character.get_wallet_journal", ActivityKind.Client)
            .SetCharacterId(characterId);

        var cacheKey = $"character-{characterId}-wallet-journal";
        var result = await GetOrCreateCachedAsync(cacheKey, async (token) =>
        {
            span.SetCacheKey(cacheKey);

            var hash = await Cache.GetOrCreateHashAsync(cacheKey, null, token);
            var response = await Client
                .Request()
                .AppendPathSegment("/characters")
                .AppendPathSegment(characterId)
                .AppendPathSegment("wallet")
                .AppendPathSegment("journal")
                .WithIfNoneMatchHeader(hash)
                .GetAsync(cancellationToken: token);
            _ = await Cache.GetOrCreateHashAsync(response, cacheKey, token);
            var result = await response.GetJsonAsync<IEnumerable<WalletJournalEntry>>();

            return result ?? [];
        }, new HybridCacheEntryOptions()
        {
            LocalCacheExpiration = TimeSpan.FromHours(1),
            Expiration = TimeSpan.FromHours(1)
        });

        return result;
    }
}