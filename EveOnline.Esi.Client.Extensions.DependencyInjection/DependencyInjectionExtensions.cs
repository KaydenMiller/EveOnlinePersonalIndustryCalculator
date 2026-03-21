using EveOnline.Esi.Client.Endpoints.Assets;
using EveOnline.Esi.Client.Endpoints.Industry;
using EveOnline.Esi.Client.Endpoints.Market;
using EveOnline.Esi.Client.Endpoints.Search;
using EveOnline.Esi.Client.Endpoints.Skills;
using EveOnline.Esi.Client.Endpoints.Ui;
using EveOnline.Esi.Client.Endpoints.Universe;
using EveOnline.Esi.Client.Endpoints.Wallet;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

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
    /// <param name="tokenProvider">An async function that acquires the access token from whatever mechanism you use to store it</param>
    /// <param name="userAgent">The user agent string to send with ESI requests</param>
    /// <param name="cacheDatabasePath">Optional path to a SQLite database file for persistent L2 caching. When null, only in-memory caching is used.</param>
    /// <param name="esiBaseAddressOverride">Defaults to: https://esi.evetech.net</param>
    /// <returns></returns>
    public static IServiceCollection AddEsiClient(this IServiceCollection services,
        Func<IServiceProvider, Task<string?>> tokenProvider,
        string userAgent,
        string? cacheDatabasePath = null,
        string? esiBaseAddressOverride = null)
    {
        if (cacheDatabasePath is not null)
        {
            var connectionString = $"Data Source={cacheDatabasePath}";
            services.AddSingleton<IDistributedCache>(sp =>
                new SqliteDistributedCache(connectionString, sp.GetRequiredService<ILogger<SqliteDistributedCache>>()));
        }

        services.AddHybridCache(options =>
        {
            options.DefaultEntryOptions = new HybridCacheEntryOptions()
            {
                LocalCacheExpiration = TimeSpan.FromMinutes(5),
                Expiration = TimeSpan.FromMinutes(5)
            };
        });

        services.AddTransient<BearerTokenHttpClientMiddleware>(provider =>
            new BearerTokenHttpClientMiddleware(tokenProvider, provider));
        services.AddTransient<PollyLoggerContextInjectionMiddleware<EsiClient>>();

        services.AddHttpClient("esi", client =>
            {
                client.BaseAddress = new Uri(esiBaseAddressOverride ?? "https://esi.evetech.net");
                client.DefaultRequestHeaders.UserAgent.ParseAdd(userAgent);
            })
            .AddHttpMessageHandler<PollyLoggerContextInjectionMiddleware<EsiClient>>()
            .AddHttpMessageHandler<BearerTokenHttpClientMiddleware>()
            .AddEsiResilience();

        services.AddTransient<AssetClient>();
        services.AddTransient<IndustryClient>();
        services.AddTransient<MarketClient>();
        services.AddTransient<SearchClient>();
        services.AddTransient<SkillClient>();
        services.AddTransient<UiClient>();
        services.AddTransient<UniverseClient>();
        services.AddTransient<WalletClient>();
        services.AddTransient<EsiClient>();

        return services;
    }
}
