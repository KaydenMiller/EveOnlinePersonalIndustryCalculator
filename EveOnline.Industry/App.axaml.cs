using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data.Core;
using Avalonia.Data.Core.Plugins;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using Avalonia.Markup.Xaml;
using EveOnline.Esi.Client;
using EveOnline.Esi.Client.Extensions.DependencyInjection;
using EveOnline.Industry.Authentication;
using EveOnline.Industry.Infrastructure.Local;
using EveOnline.Industry.Infrastructure.Local.Persistance;
using EveOnline.Industry.StaticData.Infrastructure;
using EveOnline.Industry.Services;
using EveOnline.Industry.ViewModels;
using EveOnline.Industry.Views;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;

namespace EveOnline.Industry;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        // If you use CommunityToolkit, line below is needed to remove Avalonia data validation.
        // Without this line you will get duplicate validations from both Avalonia and CT
        BindingPlugins.DataValidators.RemoveAt(0);

        // Configuration
        var configuration = new ConfigurationBuilder()
            .AddJsonFile("appsettings.json", optional: false)
            .Build();

        // Register all the services needed for the application to run
        var appVersion = Assembly.GetExecutingAssembly().GetName().Version?.ToString();
        var mainainerEmail = "kaydenmiller1@gmail.com";
        var projectGithub = "https://github.com/KaydenMiller/EveOnline.MarketMonitor";
        var esiClientVersion = Assembly.GetAssembly(typeof(EsiClient))?.GetName().Version?.ToString();
        var userAgent = $"EPIC/{appVersion} ({mainainerEmail}; +{projectGithub}) EveOnline.Esi.Client/{esiClientVersion} ASPDOTNETCORE/9.0";

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.Console()
            .CreateLogger();

        var services = new ServiceCollection();

        // Auth options from config
        services.Configure<EveOnlineAuthOptions>(configuration.GetSection("EveOnlineAuth"));

        // Token provider
        services.AddSingleton<ITokenProvider, EsiTokenProvider>();

        // ESI client with async token provider
        services.AddEsiClient(async (provider) =>
        {
            var tokenProvider = provider.GetRequiredService<ITokenProvider>();
            return await tokenProvider.GetAccessTokenAsync();
        }, userAgent, cacheDatabasePath: "./esicache.db");

        // Browser launcher
        services.AddSingleton<IBrowserLauncher, ProcessBrowserLauncher>();

        services.AddSingleton<UserPreferencesService>();
        services.AddSingleton<AuthenticationService>();
        services.AddSingleton<StructureSettingsService>(sp =>
            new StructureSettingsService(sp.GetRequiredService<UserPreferencesService>()));
        services.AddSingleton<ThemeService>(sp =>
            new ThemeService(sp.GetRequiredService<UserPreferencesService>()));
        services.AddSingleton<HaulingRateService>(sp =>
            new HaulingRateService(sp.GetRequiredService<UserPreferencesService>()));
        services.AddSingleton<StructureMarketRepository>();
        services.AddSingleton<MarketSyncService>();
        services.AddHttpClient("sde", client =>
        {
            client.DefaultRequestHeaders.UserAgent.ParseAdd(userAgent);
        });
        services.AddTransient<MainViewModel>();
        services.AddSingleton<CharacterRepository>();
        services.AddLocalDatabase("./localdata.db");
        var sdePath = Path.Combine(System.AppContext.BaseDirectory, "Assets", "sde", "evedata.sqlite");
        services.AddDbContext<EveOnlineDbContext>(options =>
        {
            options.UseSqlite($"Data Source={sdePath};Mode=ReadOnly");
        });
        services.AddLogging(builder => builder.AddSerilog());
        services.AddSingleton<SdeUpdateService>(sp =>
            new SdeUpdateService(
                sp.GetRequiredService<UserPreferencesService>(),
                sp.GetRequiredService<IHttpClientFactory>(),
                sp.GetRequiredService<EveOnlineDbContext>(),
                sp.GetRequiredService<ILogger<SdeUpdateService>>(),
                sdePath));

        // Creates a ServiceProvider containing services from the provided IServiceCollection
        var provider = services.BuildServiceProvider();

        // Configure database
        var dbContext = provider.GetRequiredService<LocalDbContext>();
        var dbCreator = dbContext.GetService<IRelationalDatabaseCreator>();
        var strategy = dbContext.Database.CreateExecutionStrategy();

        strategy.Execute("Fake State", (context, state) =>
        {
            if (dbCreator.Exists())
            {
                // Already exists we can just check migrations
                context.Database.Migrate();
                return true;
            }

            // Doesn't exist we need to create it
            dbCreator.Create();
            context.Database.Migrate();
            return true;
        }, null);

        // Apply SQLite PRAGMAs for local DB (WAL, cache, mmap, etc.)
        var localConnection = (SqliteConnection)dbContext.Database.GetDbConnection();
        localConnection.Open();
        SqlitePragmas.ApplyLocalDbPragmas(localConnection);

        // Apply read-only PRAGMAs for SDE database
        var sdeContext = provider.GetRequiredService<EveOnlineDbContext>();
        var sdeConnection = (SqliteConnection)sdeContext.Database.GetDbConnection();
        sdeConnection.Open();
        SqlitePragmas.ApplySdeReadOnlyPragmas(sdeConnection);

        // Resolve ThemeService to trigger initialization (applies saved theme)
        provider.GetRequiredService<ThemeService>();

        var vm = provider.GetRequiredService<MainViewModel>();
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Avoid duplicate validations from both Avalonia and the CommunityToolkit.
            // More info: https://docs.avaloniaui.net/docs/guides/development-guides/data-validation#manage-validationplugins
            DisableAvaloniaDataAnnotationValidation();
            desktop.MainWindow = new MainWindow
            {
                DataContext = vm
            };
        }
        else if (ApplicationLifetime is ISingleViewApplicationLifetime singleViewPlatform)
        {
            singleViewPlatform.MainView = new MainView
            {
                DataContext = vm
            };
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void DisableAvaloniaDataAnnotationValidation()
    {
        // Get an array of plugins to remove
        var dataValidationPluginsToRemove =
            BindingPlugins.DataValidators.OfType<DataAnnotationsValidationPlugin>().ToArray();

        // remove each entry found
        foreach (var plugin in dataValidationPluginsToRemove)
        {
            BindingPlugins.DataValidators.Remove(plugin);
        }
    }
}
