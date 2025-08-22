using System;
using System.IO;
using System.Net;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Web;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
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

public class AuthorizationServer
{
    private readonly string _clientId;
    private readonly string _verifier;
    private readonly string _challenge;
    private readonly ILauncher _launcher;
    private HttpListener _listener;
    private TokenResponse? _tokenResponse = null;
    private string[] _requiredScopes = [
        "esi-skills.read_skills.v1",
        "esi-wallet.read_corporation_wallet.v1",
        "esi-search.search_structures.v1",
        "esi-universe.read_structures.v1",
        "esi-assets.read_assets.v1",
        "esi-planets.manage_planets.v1",
        "esi-ui.open_window.v1",
        "esi-ui.write_waypoint.v1",
        "esi-markets.structure_markets.v1",
        "esi-corporations.read_structures.v1",
        "esi-characters.read_loyalty.v1",
        "esi-characters.read_agents_research.v1",
        "esi-industry.read_character_jobs.v1",
        "esi-markets.read_character_orders.v1",
        "esi-characters.read_blueprints.v1",
        "esi-characters.read_corporation_roles.v1",
        "esi-wallet.read_corporation_wallets.v1",
        "esi-corporations.read_divisions.v1",
        "esi-assets.read_corporation_assets.v1",
        "esi-corporations.read_blueprints.v1",
        "esi-industry.read_corporation_jobs.v1",
        "esi-markets.read_corporation_orders.v1",
        "esi-industry.read_character_mining.v1",
        "esi-industry.read_corporation_mining.v1",
        "esi-corporations.read_facilities.v1",
        "esi-wallet.read_character_wallet.v1",
    ];
    
    public AuthorizationServer(TopLevel topLevel, string clientId)
    {
        _launcher = topLevel.Launcher;
        _clientId = clientId;
        _listener = new HttpListener();
        _listener.Prefixes.Add("http://localhost:6789/");
        _listener.AuthenticationSchemes = AuthenticationSchemes.Anonymous;
        var (challenge, verifier) = Pkce.Generate();
        _verifier = verifier;
        _challenge = challenge;
    }
    
    public async Task<TokenResponse?> Authorize()
    {
        try
        {
            _listener.Start();
            var handler = Handle();

            var authorizationEndpoint = "https://login.eveonline.com/v2/oauth/authorize"
                .AppendQueryParam("response_type", "code")
                .AppendQueryParam("client_id", _clientId)
                .AppendQueryParam("redirect_uri", "http://localhost:6789/epic/authorization/callback")
                .AppendQueryParam("scope", string.Join(" ", _requiredScopes))
                .AppendQueryParam("state", Guid.NewGuid())
                .AppendQueryParam("code_challenge", _challenge)
                .AppendQueryParam("code_challenge_method", "S256")
                .ToUri();

            await _launcher.LaunchUriAsync(authorizationEndpoint);
            await handler;

            return _tokenResponse;
        }
        finally
        {
            Stop();
        }
    }
    
    public async Task Handle()
    {
        bool runServer = true;

        while (runServer)
        {
            var context = await _listener.GetContextAsync();
            var request = context.Request;
            var response = context.Response;

            if (request.HttpMethod == "GET" &&
                request.Url?.AbsolutePath.Contains("epic/authorization/callback") is true)
            {
                var url = request.Url!;
                var queries = HttpUtility.ParseQueryString(url.Query);
                var pkceCode = queries.Get("code")!;
                var pkceState = queries.Get("state")!;
                runServer = false;

                var streamWriter = new StreamWriter(response.OutputStream);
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

                await GetToken(pkceCode);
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

        var value = await tokenResponse.GetStringAsync();

        var result = await tokenResponse.GetJsonAsync<TokenResponse>();
        _tokenResponse = result;
    }

    private void Stop()
    {
        _listener.Stop();
    }
}