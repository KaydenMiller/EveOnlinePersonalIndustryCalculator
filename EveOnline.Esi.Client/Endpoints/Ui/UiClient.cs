using System.Diagnostics;
using Flurl;
using Flurl.Http;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Logging;

namespace EveOnline.Esi.Client.Endpoints.Ui;

public class UiClient : EsiClientBase
{
    public UiClient(
        IHttpClientFactory clientFactory,
        HybridCache cache,
        ILogger<UiClient> logger) : base(clientFactory, cache, logger)
    {
    }

    /// <summary>
    /// Open the market details window for a specific type in the EVE client.
    /// Fire-and-forget POST, no response body.
    /// </summary>
    public async Task OpenMarketDetailsAsync(int typeId)
    {
        using var scope = BeginEsiScope(new Dictionary<string, object>
        {
            ["TypeId"] = typeId
        });
        try
        {
            await Client
                .Request()
                .AppendPathSegment("/ui/openwindow/marketdetails/")
                .SetQueryParam("type_id", typeId)
                .PostAsync();
        }
        catch (FlurlHttpException ex)
        {
            Logger.LogWarning(ex, "Failed to open market details for type {TypeId}", typeId);
        }
    }

    /// <summary>
    /// Open the information window for a specific type in the EVE client.
    /// Fire-and-forget POST, no response body.
    /// </summary>
    public async Task OpenInfoWindowAsync(int typeId)
    {
        using var scope = BeginEsiScope(new Dictionary<string, object>
        {
            ["TypeId"] = typeId
        });
        try
        {
            await Client
                .Request()
                .AppendPathSegment("/ui/openwindow/information/")
                .SetQueryParam("target_id", typeId)
                .PostAsync();
        }
        catch (FlurlHttpException ex)
        {
            Logger.LogWarning(ex, "Failed to open info window for type {TypeId}", typeId);
        }
    }

    /// <summary>
    /// Set an autopilot waypoint in the EVE client.
    /// Fire-and-forget POST, no response body.
    /// </summary>
    public async Task SetWaypointAsync(long destinationId, bool addToBeginning = false, bool clearOtherWaypoints = false)
    {
        using var scope = BeginEsiScope(new Dictionary<string, object>
        {
            ["DestinationId"] = destinationId
        });
        try
        {
            await Client
                .Request()
                .AppendPathSegment("/ui/autopilot/waypoint/")
                .SetQueryParam("destination_id", destinationId)
                .SetQueryParam("add_to_beginning", addToBeginning)
                .SetQueryParam("clear_other_waypoints", clearOtherWaypoints)
                .PostAsync();
        }
        catch (FlurlHttpException ex)
        {
            Logger.LogWarning(ex, "Failed to set waypoint to {DestinationId}", destinationId);
        }
    }
}
