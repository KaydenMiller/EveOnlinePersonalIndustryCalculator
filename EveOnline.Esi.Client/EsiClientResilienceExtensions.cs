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
                OnRetry = (args) =>
                {
                    var logger = args.Context.Properties.GetLogger();
                    logger.LogWarning("Retrying Request {Method} {Request}",
                        args.Outcome.Result?.RequestMessage?.Method.Method,
                        args.Outcome.Result?.RequestMessage?.RequestUri);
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

                    if (IsErrorLimitReached(response))
                        return ValueTask.FromResult(true);

                    return ValueTask.FromResult(false);
                },
                BreakDurationGenerator = static args => new ValueTask<TimeSpan>(TimeSpan.FromMinutes(args.FailureCount)),
                OnOpened = (args) =>
                {
                    var logger = args.Context.Properties.GetLogger();
                    logger.LogWarning("Circuit Breaker Triggered");
                    return ValueTask.CompletedTask;
                },
                OnClosed = (args) =>
                {
                    var logger = args.Context.Properties.GetLogger();
                    logger.LogInformation("Circuit Breaker Reset");
                    return ValueTask.CompletedTask;
                },
            };
            
            handler.AddConcurrencyLimiter(MaxConcurrentConnections);
            handler.AddCircuitBreaker(exceededAllowedErrorsCircuitBreaker);
            handler.AddRetry(retryStrategy);
        });

        return builder;
    }

    private static bool IsErrorLimitReached(HttpResponseMessage response)
    {
        if ((int)response.StatusCode == 420)
        {
            // The CCP ESI api uses 420 as the rate limiting error and the standard status codes for .net don't contain that value
            return true;
        }
        
        if (response.Headers.Select(x => x.Key).Contains(EsiConstants.ErrorLimitedHeader))
        {
            // We have hit the max error limit by seeing the Deprecated Error Limited header
            return true;
        }
        
        return false;
    }
}