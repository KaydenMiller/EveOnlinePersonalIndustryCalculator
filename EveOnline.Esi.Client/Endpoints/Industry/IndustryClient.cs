using System.Net.Http.Json;
using EveOnline.Esi.Client.Endpoints.Industry.Models;
using Flurl;
using Microsoft.Extensions.Logging;

namespace EveOnline.Esi.Client.Endpoints.Industry;

public class IndustryClient : EsiClientBase
{
    public IndustryClient(
        HttpClient client,
        ILogger<IndustryClient> logger) : base(client, logger)
    {
    }

    /// <summary>
    /// Return a list of industry facilities.
    ///
    /// This route is cached for an hour.
    /// </summary>
    public async Task<IEnumerable<IndustryFacility>> ListIndustryFacilities()
    {
        using var span = Observability.Tracer.StartActivity();

        var endpoint = "/industry"
            .AppendPathSegment("facilities");

        var result = await Client.GetFromJsonAsync<IEnumerable<IndustryFacility>>(endpoint);

        return result ?? [];
    }

    /// <summary>
    /// Return cost indices for solar systems.
    ///
    /// This route is cached for an hour.
    /// </summary>
    public async Task<IEnumerable<CostIndex>> ListSolarSystemCostIndices()
    {
        using var span = Observability.Tracer.StartActivity();

        var endpoint = "/industry"
            .AppendPathSegment("systems");

        var result = await Client.GetFromJsonAsync<IEnumerable<CostIndex>>(endpoint);

        return result ?? [];
    }
}