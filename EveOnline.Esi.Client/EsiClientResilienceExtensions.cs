using System.Net;
using Flurl.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Logging;
using Polly;

namespace EveOnline.Esi.Client;

public static class EsiClientResilienceExtensions
{
    private const int MaxConcurrentConnections = 10;

    public static IHttpClientBuilder AddEsiResilience(this IHttpClientBuilder builder)
    {
        builder.AddResilienceHandler("esi-resilience", (handler) =>
        {
            var retryStrategy = new HttpRetryStrategyOptions()
            {
                BackoffType = DelayBackoffType.Exponential,
                UseJitter = true, // Adds random jitter to the delay
                MaxRetryAttempts = 3,
                Delay = TimeSpan.FromSeconds(3),
                ShouldHandle = static args =>
                {
                    var response = args.Outcome.Result;
                    if (response is null)
                        return ValueTask.FromResult(args.Outcome.Exception is not null);

                    // Retry on 429 (token-based rate limit), 5xx, and 408
                    return ValueTask.FromResult(
                        response.StatusCode == HttpStatusCode.TooManyRequests ||
                        response.StatusCode == HttpStatusCode.RequestTimeout ||
                        (int)response.StatusCode >= 500);
                },
                DelayGenerator = static args =>
                {
                    var response = args.Outcome.Result;
                    if (response is null)
                        return ValueTask.FromResult<TimeSpan?>(null); // use default backoff

                    // Honor Retry-After header from ESI 429 responses
                    if (response.StatusCode == HttpStatusCode.TooManyRequests &&
                        response.Headers.RetryAfter is not null)
                    {
                        if (response.Headers.RetryAfter.Delta.HasValue)
                        {
                            // Add 1 second buffer to the server-specified delay
                            return ValueTask.FromResult<TimeSpan?>(
                                response.Headers.RetryAfter.Delta.Value + TimeSpan.FromSeconds(1));
                        }
                    }

                    return ValueTask.FromResult<TimeSpan?>(null); // use default exponential backoff
                },
                OnRetry = (args) =>
                {
                    var logger = args.Context.Properties.GetLogger();
                    logger.LogWarning(EsiEventIds.RequestRetried,
                        "Retrying Request {Method} {Request} (attempt {Attempt}, delay {Delay}s)",
                        args.Outcome.Result?.RequestMessage?.Method.Method,
                        args.Outcome.Result?.RequestMessage?.RequestUri,
                        args.AttemptNumber + 1,
                        args.RetryDelay.TotalSeconds);
                    return ValueTask.CompletedTask;
                },
            };
            retryStrategy.DisableForUnsafeHttpMethods();

            // If any requests in the last minute are rate limited then we need to break the circuit
            var exceededAllowedErrorsCircuitBreaker = new HttpCircuitBreakerStrategyOptions()
            {
                FailureRatio = 0.1,
                MinimumThroughput = 2,
                SamplingDuration = TimeSpan.FromMinutes(1),
                ShouldHandle = (args) =>
                {
                    var response = args.Outcome.Result;
                    if (response is null)
                        return ValueTask.FromResult(false);

                    if (IsRateLimited(response))
                        return ValueTask.FromResult(true);

                    return ValueTask.FromResult(false);
                },
                BreakDurationGenerator = static args =>
                    new ValueTask<TimeSpan>(TimeSpan.FromMinutes(args.FailureCount)),
                OnOpened = (args) =>
                {
                    var logger = args.Context.Properties.GetLogger();
                    logger.LogWarning(EsiEventIds.CircuitBreakerOpened,
                        "Circuit Breaker Triggered (break duration: {Duration}s)",
                        args.BreakDuration.TotalSeconds);
                    return ValueTask.CompletedTask;
                },
                OnClosed = (args) =>
                {
                    var logger = args.Context.Properties.GetLogger();
                    logger.LogInformation(EsiEventIds.CircuitBreakerReset, "Circuit Breaker Reset");
                    return ValueTask.CompletedTask;
                },
            };

            handler.AddConcurrencyLimiter(MaxConcurrentConnections);
            handler.AddCircuitBreaker(exceededAllowedErrorsCircuitBreaker);
            handler.AddRetry(retryStrategy);
        });

        return builder;
    }

    /// <summary>
    /// Detects both legacy (420 + X-ESI-Error-Limited) and new (429) rate limiting.
    /// </summary>
    private static bool IsRateLimited(HttpResponseMessage response)
    {
        // New token-based rate limiting (HTTP 429)
        if (response.StatusCode == HttpStatusCode.TooManyRequests)
            return true;

        // Legacy ESI error rate limiting (HTTP 420)
        if ((int)response.StatusCode == 420)
            return true;

        // Deprecated header-based detection
        if (response.Headers.Select(x => x.Key).Contains(EsiConstants.ErrorLimitedHeader))
            return true;

        return false;
    }
}
