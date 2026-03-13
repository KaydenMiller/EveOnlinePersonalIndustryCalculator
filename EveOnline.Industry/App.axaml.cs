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
using EveOnline.Industry.Domain.Repositories;
using EveOnline.Industry.Infrastructure.Local.Persistance;
using EveOnline.Industry.StaticData.Infrastructure;
using EveOnline.Industry.Helpers;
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
using Serilog.Formatting.Compact;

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

        var logDirectory = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData), "EPIC", "logs");
        Directory.CreateDirectory(logDirectory);

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.Console()
            .WriteTo.File(
                new CompactJsonFormatter(),
                Path.Combine(logDirectory, "epic-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 7)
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

        services.AddSingleton<ClipboardService>();
        services.AddSingleton<WatchlistService>(sp =>
            new WatchlistService(sp.GetRequiredService<UserPreferencesService>()));
        services.AddSingleton<UserPreferencesService>();
        services.AddSingleton<AuthenticationService>();
        services.AddSingleton<StructureSettingsService>(sp =>
            new StructureSettingsService(sp.GetRequiredService<UserPreferencesService>()));
        services.AddSingleton<ThemeService>(sp =>
            new ThemeService(sp.GetRequiredService<UserPreferencesService>()));
        services.AddSingleton<HaulingRateService>(sp =>
            new HaulingRateService(sp.GetRequiredService<UserPreferencesService>()));
        services.AddSingleton<StructureMarketRepository>();
        services.AddSingleton<IStructureMarketRepository>(sp => sp.GetRequiredService<StructureMarketRepository>());
        services.AddSingleton<MarketHistoryRepository>();
        services.AddSingleton<IMarketHistoryRepository>(sp => sp.GetRequiredService<MarketHistoryRepository>());
        services.AddSingleton<MarketSyncService>();
        services.AddSingleton<BlueprintRepository>();
        services.AddSingleton<IBlueprintRepository>(sp => sp.GetRequiredService<BlueprintRepository>());
        services.AddSingleton<BlueprintBuildService>();
        services.AddSingleton<ProductionChainBuildService>();
        services.AddSingleton<IndustryJobRepository>();
        services.AddSingleton<IIndustryJobRepository>(sp => sp.GetRequiredService<IndustryJobRepository>());
        services.AddSingleton<SkillRepository>();
        services.AddSingleton<ISkillRepository>(sp => sp.GetRequiredService<SkillRepository>());
        services.AddSingleton<IndustrySyncService>(sp =>
            new IndustrySyncService(
                sp.GetRequiredService<EsiClient>(),
                sp.GetRequiredService<IIndustryJobRepository>(),
                sp.GetRequiredService<ISkillRepository>(),
                (EsiTokenProvider)sp.GetRequiredService<ITokenProvider>(),
                sp.GetRequiredService<EveOnlineDbContext>()));
        services.AddHttpClient("sde", client =>
        {
            client.DefaultRequestHeaders.UserAgent.ParseAdd(userAgent);
        });
        services.AddTransient<MainViewModel>();
        services.AddSingleton<CharacterRepository>();
        services.AddSingleton<ICharacterRepository>(sp => sp.GetRequiredService<CharacterRepository>());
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

        // Fix NodaTime Instant columns that were stored with ISO 8601 'T' format
        // instead of SQLite-compatible space format expected by EntityFrameworkCore.Sqlite.NodaTime
        FixNodaTimeInstantFormat(localConnection);

        // Apply read-only PRAGMAs for SDE database
        var sdeContext = provider.GetRequiredService<EveOnlineDbContext>();
        var sdeConnection = (SqliteConnection)sdeContext.Database.GetDbConnection();
        sdeConnection.Open();
        SqlitePragmas.ApplySdeReadOnlyPragmas(sdeConnection);

        // Resolve ThemeService to trigger initialization (applies saved theme)
        provider.GetRequiredService<ThemeService>();

        // Initialize display format converters from saved preferences
        var userPrefs = provider.GetRequiredService<UserPreferencesService>();
        IskConverter.UseAccountingNegatives = userPrefs.Preferences.UseAccountingNegatives;
        SettingsViewModel.ApplyColorPalette(userPrefs.Preferences.NegativeColorPalette);
        DataGridColumnWidthBehavior.PreferencesService = userPrefs;

        var vm = provider.GetRequiredService<MainViewModel>();
        var clipboardService = provider.GetRequiredService<ClipboardService>();
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Avoid duplicate validations from both Avalonia and the CommunityToolkit.
            // More info: https://docs.avaloniaui.net/docs/guides/development-guides/data-validation#manage-validationplugins
            DisableAvaloniaDataAnnotationValidation();
            var mainWindow = new MainWindow
            {
                DataContext = vm
            };
            desktop.MainWindow = mainWindow;

            // Initialize clipboard service once window is available
            mainWindow.Opened += (_, _) =>
            {
                clipboardService.InitializeFromTopLevel(mainWindow);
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

    private static void FixNodaTimeInstantFormat(SqliteConnection connection)
    {
        // Replaces 'T' with ' ' and strips trailing 'Z' in Instant columns
        // so they match the 'uuuu-MM-dd HH:mm:ss' format expected by EF NodaTime.
        string[] fixups =
        [
            "UPDATE structure_markets SET SyncedAt = REPLACE(REPLACE(SyncedAt, 'T', ' '), 'Z', '') WHERE SyncedAt LIKE '%T%'",
            "UPDATE structure_markets SET created_at = REPLACE(REPLACE(created_at, 'T', ' '), 'Z', '') WHERE created_at LIKE '%T%'",
            "UPDATE structure_markets SET updated_at = REPLACE(REPLACE(updated_at, 'T', ' '), 'Z', '') WHERE updated_at LIKE '%T%'",
            "UPDATE market_items SET created_at = REPLACE(REPLACE(created_at, 'T', ' '), 'Z', '') WHERE created_at LIKE '%T%'",
            "UPDATE market_items SET updated_at = REPLACE(REPLACE(updated_at, 'T', ' '), 'Z', '') WHERE updated_at LIKE '%T%'",
            "UPDATE order_infos SET created_at = REPLACE(REPLACE(created_at, 'T', ' '), 'Z', '') WHERE created_at LIKE '%T%'",
            "UPDATE order_infos SET updated_at = REPLACE(REPLACE(updated_at, 'T', ' '), 'Z', '') WHERE updated_at LIKE '%T%'",
            // Auth token Instant columns
            "UPDATE [user] SET token_expired_at = REPLACE(REPLACE(token_expired_at, 'T', ' '), 'Z', '') WHERE token_expired_at LIKE '%T%'",
            "UPDATE [user] SET token_issued_at = REPLACE(REPLACE(token_issued_at, 'T', ' '), 'Z', '') WHERE token_issued_at LIKE '%T%'",
            "UPDATE [user] SET created_at = REPLACE(REPLACE(created_at, 'T', ' '), 'Z', '') WHERE created_at LIKE '%T%'",
            "UPDATE [user] SET updated_at = REPLACE(REPLACE(updated_at, 'T', ' '), 'Z', '') WHERE updated_at LIKE '%T%'",
            // Characters Instant columns
            "UPDATE characters SET created_at = REPLACE(REPLACE(created_at, 'T', ' '), 'Z', '') WHERE created_at LIKE '%T%'",
            "UPDATE characters SET updated_at = REPLACE(REPLACE(updated_at, 'T', ' '), 'Z', '') WHERE updated_at LIKE '%T%'",
        ];

        foreach (var sql in fixups)
        {
            using var cmd = connection.CreateCommand();
            cmd.CommandText = sql;
            cmd.ExecuteNonQuery();
        }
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
