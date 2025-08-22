using System.Net.Http.Headers;

namespace EveOnline.Esi.Client.Extensions.DependencyInjection;

public class BearerTokenHttpClientMiddleware : DelegatingHandler
{
    private readonly AuthenticationHeaderValue _authenticationHeader;

    public BearerTokenHttpClientMiddleware(
        AuthenticationHeaderValue authenticationHeader)
    {
        _authenticationHeader = authenticationHeader;
    }
    
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        request.Headers.Authorization = _authenticationHeader;
        return base.SendAsync(request, cancellationToken);
    }
}