using System.Net.Http.Headers;
using EveOnline.Esi.Client.Endpoints.Industry;
using EveOnline.Esi.Client.Endpoints.Market;
using EveOnline.Esi.Client.Endpoints.Skills;
using EveOnline.Esi.Client.Endpoints.Wallet;
using Microsoft.Extensions.DependencyInjection;

namespace EveOnline.Esi.Client.Extensions.DependencyInjection;

public static class DependencyInjectionExtensions
{
    /// <summary>
    /// 
    /// </summary>
    /// <param name="services"></param>
    /// <param name="tokenProvider">The token provider is a function that acquires the access token from whatever mechanism you use to store it</param>
    /// <param name="esiBaseAddressOverride">Defaults to: https://esi.evetech.net</param>
    /// <returns></returns>
    public static IServiceCollection AddEsiClient(this IServiceCollection services, 
        Func<IServiceProvider, string?> tokenProvider,
        string? esiBaseAddressOverride = null)
    {
        services.AddTransient<AuthenticationHeaderValue>((provider) =>
        {
            var accessToken = tokenProvider.Invoke(provider);
            return new AuthenticationHeaderValue("Bearer", accessToken);
        });
        
        services
            .AddHttpClient(nameof(IndustryClient), client =>
            {
                client.BaseAddress = new Uri(esiBaseAddressOverride ?? "https://esi.evetech.net");
            })
            .AddEsiResilience()
            .AddHttpMessageHandler<BearerTokenHttpClientMiddleware>()
            .AddTypedClient<IndustryClient>();
        services
            .AddHttpClient(nameof(MarketClient), client =>
            {
                client.BaseAddress = new Uri(esiBaseAddressOverride ?? "https://esi.evetech.net");
            })
            .AddHttpMessageHandler<BearerTokenHttpClientMiddleware>()
            .AddTypedClient<MarketClient>(); 
        services
            .AddHttpClient(nameof(SkillClient), client =>
            {
                client.BaseAddress = new Uri(esiBaseAddressOverride ?? "https://esi.evetech.net");
            })
            .AddHttpMessageHandler<BearerTokenHttpClientMiddleware>()
            .AddTypedClient<SkillClient>();
        services
            .AddHttpClient(nameof(WalletClient), client =>
            {
                client.BaseAddress = new Uri(esiBaseAddressOverride ?? "https://esi.evetech.net");
            })
            .AddHttpMessageHandler<BearerTokenHttpClientMiddleware>()
            .AddTypedClient<WalletClient>();

        services.AddSingleton<EsiClient>();

        return services;
    }
}