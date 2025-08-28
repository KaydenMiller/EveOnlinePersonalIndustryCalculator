using System.Net.Http.Headers;
using EveOnline.Esi.Client.Endpoints.Industry;
using EveOnline.Esi.Client.Endpoints.Market;
using EveOnline.Esi.Client.Endpoints.Skills;
using EveOnline.Esi.Client.Endpoints.Wallet;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;

namespace EveOnline.Esi.Client.Extensions.DependencyInjection;

public static class DependencyInjectionExtensions
{
    /// <summary>
    /// Configures the EVE Online ESI Client with caching, error handling and retry logic. This is intended to be used with
    /// the Microsoft.DependencyInjection framework and has not been tested with other approaches. <br /><br />
    ///
    /// You can add the ESI Client services manually, but you will need to handle the error handling and retry logic yourself as well as
    /// register the appropriate HybridCache services.
    /// </summary>
    /// <param name="services"></param>
    /// <param name="tokenProvider">The token provider is a function that acquires the access token from whatever mechanism you use to store it</param>
    /// <param name="esiBaseAddressOverride">Defaults to: https://esi.evetech.net</param>
    /// <returns></returns>
    public static IServiceCollection AddEsiClient(this IServiceCollection services, 
        Func<IServiceProvider, string?> tokenProvider,
        string userAgent,
        string? esiBaseAddressOverride = null)
    {
        services.AddHybridCache(options =>
        {
            options.DefaultEntryOptions = new HybridCacheEntryOptions()
            {
                LocalCacheExpiration = TimeSpan.FromMinutes(5),
                Expiration = TimeSpan.FromMinutes(5)
            };
        });
        
        services.AddTransient<AuthenticationHeaderValue>((provider) =>
        {
            var accessToken = tokenProvider.Invoke(provider);
            return new AuthenticationHeaderValue("Bearer", accessToken);
        });
        services.AddTransient<PollyLoggerContextInjectionMiddleware<EsiClient>>();
        services.AddTransient<BearerTokenHttpClientMiddleware>();

        services.AddHttpClient("esi", client =>
            {
                client.BaseAddress = new Uri(esiBaseAddressOverride ?? "https://esi.evetech.net");
                client.DefaultRequestHeaders.UserAgent.ParseAdd(userAgent);
            })
            .AddHttpMessageHandler<PollyLoggerContextInjectionMiddleware<EsiClient>>()
            .AddHttpMessageHandler<BearerTokenHttpClientMiddleware>()
            .AddEsiResilience();
        
        services.AddTransient<IndustryClient>();
        services.AddTransient<MarketClient>();
        services.AddTransient<SkillClient>();
        services.AddTransient<WalletClient>();
        services.AddTransient<EsiClient>();

        return services;
    }
}