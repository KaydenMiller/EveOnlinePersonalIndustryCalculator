using System.Net.Http.Json;
using EveOnline.Esi.Client.Endpoints.Wallet.Models;
using Flurl;
using Microsoft.Extensions.Logging;

namespace EveOnline.Esi.Client.Endpoints.Wallet;

public class WalletClient : EsiClientBase
{
    public WalletClient(
        HttpClient client,
        ILogger<WalletClient> logger) : base(client, logger)
    {
    }

    public async Task<long> GetCharacterWalletBalance(long characterId)
    {
        using var span = Observability.Tracer.StartActivity()
            .SetCharacterId(characterId);

        var endpoint = "/characters"
            .AppendPathSegment(characterId)
            .AppendPathSegment("wallet");
        
        var result = await Client.GetFromJsonAsync<long>(endpoint);

        return result;
    }

    public async Task<IEnumerable<WalletJournalEntry>> GetCharacterWalletJournal(long characterId)
    {
        using var span = Observability.Tracer.StartActivity()
            .SetCharacterId(characterId);

        var endpoint = "/characters"
            .AppendPathSegment(characterId)
            .AppendPathSegment("wallet")
            .AppendPathSegment("journal");
        
        var result =
            await Client.GetFromJsonAsync<IEnumerable<WalletJournalEntry>>(endpoint);

        return result ?? [];
    }
}