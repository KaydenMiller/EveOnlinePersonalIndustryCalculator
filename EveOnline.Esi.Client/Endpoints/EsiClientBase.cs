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

    protected IDisposable? BeginEsiScope(Dictionary<string, object> context)
    {
        var scope = new Dictionary<string, object>(context)
        {
            ["ExternalService"] = "ESI"
        };
        return Logger.BeginScope(scope);
    }

    protected async Task<T> GetOrCreateCachedAsync<T>(
        string cacheKey,
        Func<CancellationToken, Task<T>> factory,
        HybridCacheEntryOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var cacheMiss = false;

        var result = await Cache.GetOrCreateAsync(cacheKey, async (token) =>
        {
            cacheMiss = true;
            Logger.LogInformation("Cache miss for {CacheKey}, querying ESI API", cacheKey);
            return await factory(token);
        }, options, cancellationToken: cancellationToken);

        if (!cacheMiss)
        {
            Logger.LogInformation("Cache hit for {CacheKey}", cacheKey);
        }

        return result;
    }
}