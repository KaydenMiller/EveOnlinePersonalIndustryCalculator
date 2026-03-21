using EveOnline.Esi.Client.Extensions.DependencyInjection;
using EveOnline.Industry.Authentication;
using EveOnline.Industry.Domain.Repositories;
using EveOnline.Industry.Infrastructure.Local.Persistance;
using EveOnline.Industry.Observability;
using EveOnline.Industry.Services;
using EveOnline.Industry.StaticData.Infrastructure;
using EveOnline.Industry.ViewModels;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Serilog;

namespace EveOnline.Industry.Startup;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddEpicConfiguration(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<EveOnlineAuthOptions>(configuration.GetSection("EveOnlineAuth"));
        services.Configure<TelemetrySettings>(configuration.GetSection("Telemetry"));
        return services;
    }

    public static IServiceCollection AddAuthenticationServices(
        this IServiceCollection services,
        string userAgent)
    {
        services.AddSingleton<ITokenProvider, EsiTokenProvider>();
        services.AddEsiClient(async provider =>
        {
            var tokenProvider = provider.GetRequiredService<ITokenProvider>();
            return await tokenProvider.GetAccessTokenAsync();
        }, userAgent, cacheDatabasePath: "./esicache.db");
        services.AddSingleton<IBrowserLauncher, ProcessBrowserLauncher>();
        services.AddSingleton<AuthenticationService>();
        return services;
    }

    public static IServiceCollection AddUserServices(
        this IServiceCollection services,
        UserPreferencesService prefsService)
    {
        services.AddSingleton(prefsService);
        services.AddSingleton<ClipboardService>();
        services.AddSingleton<WatchlistService>();
        services.AddSingleton<StructureSettingsService>();
        services.AddSingleton<ThemeService>();
        services.AddSingleton<HaulingRateService>();
        return services;
    }

    public static IServiceCollection AddRepositories(this IServiceCollection services)
    {
        services.AddSingleton<IStructureMarketRepository, StructureMarketRepository>();
        services.AddSingleton<IMarketHistoryRepository, MarketHistoryRepository>();
        services.AddSingleton<ICharacterRepository, CharacterRepository>();
        services.AddSingleton<IBlueprintRepository, BlueprintRepository>();
        services.AddSingleton<IIndustryJobRepository, IndustryJobRepository>();
        services.AddSingleton<ISkillRepository, SkillRepository>();
        services.AddSingleton<IAssetRepository, AssetRepository>();
        return services;
    }

    public static IServiceCollection AddDomainServices(this IServiceCollection services)
    {
        services.AddSingleton<MarketSyncService>();
        services.AddSingleton<BlueprintBuildService>();
        services.AddSingleton<ProductionChainBuildService>();
        services.AddSingleton<IndustrySyncService>();
        services.AddSingleton<AssetSyncService>();
        return services;
    }

    public static IServiceCollection AddSdeServices(
        this IServiceCollection services,
        string userAgent)
    {
        services.AddHttpClient("sde", client =>
        {
            client.DefaultRequestHeaders.UserAgent.ParseAdd(userAgent);
        });
        services.AddSingleton<SdeUpdateService>();
        return services;
    }

    public static IServiceCollection AddEpicLogging(this IServiceCollection services)
    {
        services.AddLogging(builder => builder.AddSerilog());
        services.AddTransient<MainViewModel>();
        return services;
    }
}
