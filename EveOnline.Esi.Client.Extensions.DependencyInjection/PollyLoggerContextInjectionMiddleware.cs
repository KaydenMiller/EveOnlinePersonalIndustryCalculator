using Microsoft.Extensions.Logging;
using Polly;

namespace EveOnline.Esi.Client.Extensions.DependencyInjection;



public class PollyLoggerContextInjectionMiddleware<T> : DelegatingHandler
{
    private readonly ILogger<T> _logger;

    public PollyLoggerContextInjectionMiddleware(ILogger<T> logger)
    {
        _logger = logger;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var context = ResilienceContextPool.Shared.Get(cancellationToken);
        context.Properties.Set<ILogger>(PollyResilienceKeys.Logger, _logger);
        return base.SendAsync(request, cancellationToken);
    }
}