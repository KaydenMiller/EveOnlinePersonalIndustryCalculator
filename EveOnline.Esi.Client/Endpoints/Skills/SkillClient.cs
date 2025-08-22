using System.Net.Http.Json;
using EveOnline.Esi.Client.Endpoints.Skills.Models;
using Flurl;
using Microsoft.Extensions.Logging;

namespace EveOnline.Esi.Client.Endpoints.Skills;

public class SkillClient : EsiClientBase
{
    public SkillClient(
        HttpClient client,
        ILogger<SkillClient> logger) : base(client, logger)
    {
    }
    
    public async Task<GetCharacterSkillsResponse> GetCharacterSkills(long characterId)
    {
        using var span = Observability.Tracer.StartActivity()
            .SetCharacterId(characterId);

        var endpoint = "/characters"
            .AppendPathSegment(characterId)
            .AppendPathSegment("skills");
        
        var result = await Client.GetFromJsonAsync<GetCharacterSkillsResponse>(endpoint);
        
        return result;
    }
}