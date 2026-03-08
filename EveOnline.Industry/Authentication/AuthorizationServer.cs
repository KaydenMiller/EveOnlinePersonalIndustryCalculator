using System;
using System.IO;
using System.Net;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using EveOnline.Esi.Client.Authorization;
using Flurl;
using Flurl.Http;

namespace EveOnline.Industry.Authentication;

public class TokenResponse
{
    [JsonPropertyName("access_token")]
    public string AccessToken { get; set; }

    [JsonPropertyName("refresh_token")]
    public string RefreshToken { get; set; }
}

public class AuthorizationServer : IDisposable
{
    private readonly string _clientId;
    private readonly string _verifier;
    private readonly string _challenge;
    private readonly IBrowserLauncher _browserLauncher;
    private readonly HttpListener _listener;
    private readonly string _state;
    private readonly string[] _requiredScopes;
    private TokenResponse? _tokenResponse;

    public AuthorizationServer(IBrowserLauncher browserLauncher, string clientId, string[] scopes)
    {
        _browserLauncher = browserLauncher;
        _clientId = clientId;
        _requiredScopes = scopes;
        _state = Guid.NewGuid().ToString();
        _listener = new HttpListener();
        _listener.Prefixes.Add("http://localhost:6789/");
        _listener.AuthenticationSchemes = AuthenticationSchemes.Anonymous;
        var (challenge, verifier) = Pkce.Generate();
        _verifier = verifier;
        _challenge = challenge;
    }

    public async Task<TokenResponse?> Authorize(CancellationToken cancellationToken = default)
    {
        using var timeoutCts = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);

        try
        {
            _listener.Start();
            var handler = Handle(linkedCts.Token);

            var authorizationEndpoint = "https://login.eveonline.com/v2/oauth/authorize"
                .AppendQueryParam("response_type", "code")
                .AppendQueryParam("client_id", _clientId)
                .AppendQueryParam("redirect_uri", "http://localhost:6789/epic/authorization/callback")
                .AppendQueryParam("scope", string.Join(" ", _requiredScopes))
                .AppendQueryParam("state", _state)
                .AppendQueryParam("code_challenge", _challenge)
                .AppendQueryParam("code_challenge_method", "S256")
                .ToUri();

            _browserLauncher.LaunchUri(authorizationEndpoint);
            await handler;

            return _tokenResponse;
        }
        finally
        {
            _listener.Stop();
        }
    }

    private async Task Handle(CancellationToken cancellationToken)
    {
        while (true)
        {
            HttpListenerContext context;
            try
            {
                context = await _listener.GetContextAsync().WaitAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            var request = context.Request;
            var response = context.Response;

            if (request.HttpMethod == "GET" &&
                request.Url?.AbsolutePath.Contains("epic/authorization/callback") is true)
            {
                var url = request.Url!;
                var queries = HttpUtility.ParseQueryString(url.Query);
                var pkceCode = queries.Get("code");
                var returnedState = queries.Get("state");

                if (returnedState != _state)
                {
                    response.StatusCode = 400;
                    response.ContentType = "text/html";
                    await using (var sw = new StreamWriter(response.OutputStream))
                    {
                        await sw.WriteAsync("<html><body><h1>Authentication failed: invalid state parameter</h1></body></html>");
                    }
                    response.Close();
                    return;
                }

                response.ContentType = "text/html";
                await using (var streamWriter = new StreamWriter(response.OutputStream))
                {
                    await streamWriter.WriteAsync("""
                                                  <html>
                                                      <head>
                                                          <title>EPIC: Success</title>
                                                      </head>
                                                      <body>
                                                          <h1>SUCCESSFULLY LOGGED IN</h1>
                                                      </body>
                                                  </html>
                                                  """);
                }
                response.Close();

                if (pkceCode is not null)
                {
                    await GetToken(pkceCode);
                }

                return;
            }
        }
    }

    private async Task GetToken(string code)
    {
        var tokenResponse = await "https://login.eveonline.com/v2/oauth/token"
            .PostUrlEncodedAsync(new
            {
                grant_type = "authorization_code",
                code = code,
                client_id = _clientId,
                code_verifier = _verifier
            });

        var result = await tokenResponse.GetJsonAsync<TokenResponse>();
        _tokenResponse = result;
    }

    public void Dispose()
    {
        ((IDisposable)_listener).Dispose();
    }
}
