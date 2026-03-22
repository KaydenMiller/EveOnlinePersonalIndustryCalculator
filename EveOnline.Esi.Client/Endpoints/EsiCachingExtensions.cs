using Flurl;
using Flurl.Http;
using Microsoft.Extensions.Caching.Hybrid;

namespace EveOnline.Esi.Client.Endpoints;

public static class EsiCachingExtensions
{

    
    public static ValueTask<string?> GetOrCreateHashAsync(this HybridCache cache, string cacheKey, string? hashValue, CancellationToken token)
    {
        var hash = cache.GetOrCreateAsync<string?>($"{cacheKey}:hash", (_) =>
        {
            return ValueTask.FromResult<string?>(hashValue);
        }, cancellationToken: token);

        return hash;
    }

    public static ValueTask<string?> GetOrCreateHashAsync(this HybridCache cache, IFlurlResponse response,
        string cacheKey, CancellationToken token)
    {
        response.Headers.TryGetFirst(EsiConstants.CacheETagHeader, out var etag);
        return cache.GetOrCreateHashAsync(cacheKey, etag, token);
    }
    
    public static async ValueTask SetHashAsync(this HybridCache cache, IFlurlResponse response,
        string cacheKey, CancellationToken token)
    {
        if (!response.Headers.TryGetFirst(EsiConstants.CacheETagHeader, out var etag) || etag is null)
            return;

        await cache.SetAsync(
            $"{cacheKey}:hash",
            etag,
            new HybridCacheEntryOptions
            {
                Expiration = TimeSpan.FromMinutes(10),
                LocalCacheExpiration = TimeSpan.FromMinutes(10)
            },
            cancellationToken: token);
    }

    public static IFlurlRequest WithIfNoneMatchHeader(this Url url, string? hash)
    {
        return new FlurlRequest(url).WithIfNoneMatchHeader(hash);
    }

    public static IFlurlRequest WithIfNoneMatchHeader(this IFlurlRequest request, string? hash)
    {
        return request.WithHeader("If-None-Match", hash);
    }
}