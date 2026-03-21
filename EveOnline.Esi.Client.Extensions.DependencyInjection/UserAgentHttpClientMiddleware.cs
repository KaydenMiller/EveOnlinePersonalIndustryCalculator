namespace EveOnline.Esi.Client.Extensions.DependencyInjection;

/// <summary>
/// User-Agent middleware for ESI requests.
/// Not currently active — the User-Agent is set directly on the HttpClient
/// via DefaultRequestHeaders in DependencyInjectionExtensions.AddEsiClient().
/// Kept as a stub for future use if per-request User-Agent customization is needed.
/// </summary>
public class UserAgentHttpClientMiddleware : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        // User-Agent is already set on the HttpClient via DefaultRequestHeaders.
        // This middleware is a no-op placeholder.
        return base.SendAsync(request, cancellationToken);
    }
}