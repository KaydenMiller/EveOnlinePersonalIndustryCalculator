using System.Net.Http.Headers;

namespace EveOnline.Esi.Client.Extensions.DependencyInjection;

public class BearerTokenHttpClientMiddleware : DelegatingHandler
{
    private readonly Func<IServiceProvider, Task<string?>> _tokenProvider;
    private readonly IServiceProvider _serviceProvider;

    public BearerTokenHttpClientMiddleware(
        Func<IServiceProvider, Task<string?>> tokenProvider,
        IServiceProvider serviceProvider)
    {
        _tokenProvider = tokenProvider;
        _serviceProvider = serviceProvider;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = await _tokenProvider(_serviceProvider);
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
        return await base.SendAsync(request, cancellationToken);
    }
}
