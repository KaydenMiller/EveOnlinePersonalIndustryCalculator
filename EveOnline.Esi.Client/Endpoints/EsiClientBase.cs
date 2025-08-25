using Flurl.Http;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Logging;

namespace EveOnline.Esi.Client.Endpoints;

public abstract class EsiClientBase
{
    protected readonly HybridCache Cache;
    protected readonly HttpClient HttpClient;
    protected readonly FlurlClient Client;
    protected readonly ILogger Logger;

    public EsiClientBase(
        IHttpClientFactory clientFactory,
        HybridCache cache,
        ILogger logger)
    {
        Cache = cache;
        HttpClient = clientFactory.CreateClient("esi");
        Client = new FlurlClient(HttpClient);
        Logger = logger;
    }
}