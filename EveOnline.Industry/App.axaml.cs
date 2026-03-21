using System.IO;
using System.Linq;
using System.Reflection;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data.Core.Plugins;
using Avalonia.Markup.Xaml;
using EveOnline.Esi.Client;
using EveOnline.Industry.Authentication;
using EveOnline.Industry.Infrastructure.Local;
using EveOnline.Industry.Observability;
using EveOnline.Industry.Services;
using EveOnline.Industry.Startup;
using EveOnline.Industry.StaticData.Infrastructure;
using EveOnline.Industry.ViewModels;
using EveOnline.Industry.Views;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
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
        BindingPlugins.DataValidators.RemoveAt(0);

        var configuration = new ConfigurationBuilder()
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile("serilog.json", optional: true)
            .Build();

        var appVersion = Assembly.GetExecutingAssembly().GetName().Version?.ToString();
        var userAgent = BuildUserAgent(appVersion);

        // Phase 1: Observability (must precede DI — loggers needed for all services)
        var userPreferencesService = new UserPreferencesService();
        var obs = ObservabilityBootstrapper.Configure(configuration, userPreferencesService, appVersion);

        // Phase 2: DI
        var sdePath = Path.Combine(System.AppContext.BaseDirectory, "Assets", "sde", "evedata.sqlite");
        var services = new ServiceCollection();
        services.AddSingleton(new SdeDatabasePath(sdePath));
        services
            .AddEpicConfiguration(configuration)
            .AddAuthenticationServices(userAgent)
            .AddUserServices(userPreferencesService)
            .AddRepositories()
            .AddDomainServices()
            .AddSdeServices(userAgent)
            .AddEpicLogging();
        services.AddDbContext<EveOnlineDbContext>(options =>
            options.UseSqlite($"Data Source={sdePath};Mode=ReadOnly"));
        services.AddLocalDatabase("./localdata.db");

        var provider = services.BuildServiceProvider();

        // Phase 3: Post-build wiring
        obs.TokenProviderRef.SetProvider(provider.GetRequiredService<ITokenProvider>());
        userPreferencesService.SetLogger(provider.GetRequiredService<Microsoft.Extensions.Logging.ILogger<UserPreferencesService>>());

        // Phase 4: Database
        DatabaseInitializer.Initialize(provider);

        // Phase 5: UI
        UiInitializer.Initialize(provider);

        // Phase 6: Window
        var vm = provider.GetRequiredService<MainViewModel>();
        var clipboardService = provider.GetRequiredService<ClipboardService>();
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            DisableAvaloniaDataAnnotationValidation();
            var mainWindow = new MainWindow { DataContext = vm };
            desktop.MainWindow = mainWindow;
            mainWindow.Opened += (_, _) => clipboardService.InitializeFromTopLevel(mainWindow);
            desktop.Exit += (_, e) =>
            {
                Log.Information("EPIC shutting down (exit code {ExitCode})", e.ApplicationExitCode);
                Log.CloseAndFlush();
            };
        }
        else if (ApplicationLifetime is ISingleViewApplicationLifetime singleViewPlatform)
        {
            singleViewPlatform.MainView = new MainView { DataContext = vm };
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static string BuildUserAgent(string? appVersion)
    {
        var maintainerEmail = "kaydenmiller1@gmail.com";
        var projectGithub = "https://github.com/KaydenMiller/EveOnlinePersonalIndustryCalculator";
        var esiClientVersion = Assembly.GetAssembly(typeof(EsiClient))?.GetName().Version?.ToString();
        return $"EPIC/{appVersion} ({maintainerEmail}; +{projectGithub}) EveOnline.Esi.Client/{esiClientVersion}";
    }

    private void DisableAvaloniaDataAnnotationValidation()
    {
        var dataValidationPluginsToRemove =
            BindingPlugins.DataValidators.OfType<DataAnnotationsValidationPlugin>().ToArray();
        foreach (var plugin in dataValidationPluginsToRemove)
        {
            BindingPlugins.DataValidators.Remove(plugin);
        }
    }
}
