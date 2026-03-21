using System.Diagnostics;
using EveOnline.Esi.Client.Endpoints.Skills.Models;
using EveOnline.Core.Ids;
using Flurl.Http;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Logging;

namespace EveOnline.Esi.Client.Endpoints.Skills;

public class SkillClient : EsiClientBase
{
    public SkillClient(
        IHttpClientFactory clientFactory,
        HybridCache cache,
        ILogger<SkillClient> logger) : base(clientFactory, cache, logger)
    {
    }
    
    /// <summary>
    /// List all trained skills for the given character
    /// 
    /// This route is cached for 2 minutes.
    /// </summary>
    /// <param name="characterId"></param>
    public async Task<GetCharacterSkillsResponse> GetCharacterSkills(CharacterId characterId)
    {
        using var scope = BeginEsiScope(new Dictionary<string, object>
        {
            ["CharacterId"] = characterId.Value
        });
        using var span = Observability.Tracer.StartActivity("esi.character.get_skills", ActivityKind.Client)
            .SetCharacterId(characterId);

        var cacheKey = $"character-{characterId}-skills";
        var result = await GetOrCreateCachedAsync(cacheKey, async (token) =>
        {
            span.SetCacheKey(cacheKey);
            var result = await Client
                .Request()
                .AppendPathSegment("characters")
                .AppendPathSegment(characterId)
                .AppendPathSegment("skills")
                .GetJsonAsync<GetCharacterSkillsResponse>(cancellationToken: token);
            
            if (result is null)
                throw new Exception($"Error parsing {nameof(GetCharacterSkillsResponse)}");
            
            return result;
        }, new HybridCacheEntryOptions()
        {
            LocalCacheExpiration = TimeSpan.FromMinutes(2),
            Expiration = TimeSpan.FromMinutes(2)
        });

        return result;
    }
}