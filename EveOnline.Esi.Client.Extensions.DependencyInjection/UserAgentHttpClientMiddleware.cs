using System.Text;

namespace EveOnline.Esi.Client.Extensions.DependencyInjection;

public class UserAgentHttpClientMiddleware : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var sb = new StringBuilder();
        sb.Append("User-Agent: <product> / <product-version> <comment>");
        sb.Append("(<system-information>)");
        sb.Append("<platform>");
        sb.Append("(<platform-details>)");
        sb.Append("<extensions>");
        
        // request.Headers.UserAgent = sb.ToString();
        
        return base.SendAsync(request, cancellationToken);
    }
}