namespace EveOnline.Esi.Client;

public static class EsiConstants
{
    /// <summary>
    /// Errors left in this time frame
    /// </summary>
    public const string ErrorLimitRemainingHeader = "X-ESI-Error-Limit-Remain";
    
    /// <summary>
    /// Seconds left until next frame and errors reset to zero
    /// </summary>
    public const string ErrorLimitResetHeader = "X-ESI-Error-Limit-Reset";

    /// <summary>
    /// This header is returned when the number of remaining error hits zero. Eventually this will be removed and will
    /// instead receive a `420` error message.  
    /// </summary>
    public const string ErrorLimitedHeader = "X-ESI-Error-Limited";

    /// <summary>
    /// The number of errors allowed in a 60-second period.
    /// </summary>
    public const int MaxAllowedErrorLimit = 100;

    // New token-based rate limiting headers (rolling out per endpoint group)
    public const string RateLimitGroupHeader = "X-Ratelimit-Group";
    public const string RateLimitLimitHeader = "X-Ratelimit-Limit";
    public const string RateLimitRemainingHeader = "X-Ratelimit-Remaining";
    public const string RateLimitUsedHeader = "X-Ratelimit-Used";

    /// <summary>
    /// Represents when the resource cache in ESI should expire,
    /// that is when updated data should be available. You should not update before that.
    /// If you update before, the best case scenario is that you will get a cached result,
    /// wasting resources on both side of the request. In the worst case scenario you will get new data,
    /// and it may count as circumventing the ESI caching. Circumventing the ESI caching can get you banned from ESI.
    /// </summary>
    public const string CacheExpiresHeader = "expires";

    /// <summary>
    /// Indicates when the data was last updated in the cache.
    /// </summary>
    public const string CacheLastModifiedHeader = "last-modified";
    
    /// <summary>
    /// A hash of the content. Once you have received that header with a response,
    /// in a subsequent request you can add the If-None-Match header set to the last retrieved value.
    /// If the data did not change since the last cached value, the server will return a 304 response
    /// code instead of e.g. 200, meaning there is no change to handle.
    /// </summary>
    public const string CacheETagHeader = "ETag";
}