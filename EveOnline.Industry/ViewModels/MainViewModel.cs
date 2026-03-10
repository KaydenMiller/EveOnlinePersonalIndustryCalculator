using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EveOnline.Core.Ids;
using EveOnline.Esi.Client;
using EveOnline.Industry.Infrastructure.Local.Persistance;
using EveOnline.Industry.Services;
using EveOnline.Industry.StaticData.Infrastructure;

namespace EveOnline.Industry.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private static readonly TimeSpan SyncCooldown = TimeSpan.FromMinutes(30);

    [ObservableProperty]
    private string _greeting = "Welcome to EPIC";

    [ObservableProperty]
    private string _statusMessage = "Ready";

    [ObservableProperty]
    private string _characterName = "";

    [ObservableProperty]
    private bool _isAuthenticated;

    [ObservableProperty]
    private bool _isSyncing;

    [ObservableProperty]
    private double _syncProgress;

    [ObservableProperty]
    private ViewModelBase? _currentView;

    [ObservableProperty]
    private NavigationItem? _selectedNavigationItem;

    [ObservableProperty]
    private string _lastSyncedText = "Never synced";

    public ObservableCollection<NavigationItem> NavigationItems { get; } = new();

    private readonly EsiClient _esi;
    private readonly AuthenticationService _authentication;
    private readonly StructureSettingsService _structureSettings;
    private readonly ThemeService _themeService;
    private readonly EveOnlineDbContext _sdeDb;
    private readonly UserPreferencesService? _preferencesService;
    private readonly MarketSyncService? _marketSyncService;
    private readonly StructureMarketRepository? _marketRepository;
    private readonly SdeUpdateService? _sdeUpdateService;
    private readonly HaulingRateService? _haulingRateService;
    private readonly List<NavigationItem> _allNavigationItems = new();
    private CharacterId? _authenticatedCharacterId;
    private DateTimeOffset? _lastSyncedAt;

    /// <summary>
    /// Callback for showing a confirmation dialog. Set by the View's code-behind.
    /// Returns true if the user confirms, false if they cancel.
    /// </summary>
    public Func<string, string, Task<bool>>? ConfirmAction { get; set; }

    public MainViewModel()
    {
        _structureSettings = new StructureSettingsService();
        _themeService = new ThemeService();
        InitializeNavigation();
    }

    public MainViewModel(
        EsiClient esi,
        AuthenticationService authentication,
        StructureSettingsService structureSettings,
        EveOnlineDbContext sdeDb,
        ThemeService themeService,
        UserPreferencesService preferencesService,
        MarketSyncService marketSyncService,
        StructureMarketRepository marketRepository,
        SdeUpdateService sdeUpdateService,
        HaulingRateService haulingRateService)
    {
        _esi = esi;
        _authentication = authentication;
        _structureSettings = structureSettings;
        _sdeDb = sdeDb;
        _themeService = themeService;
        _preferencesService = preferencesService;
        _marketSyncService = marketSyncService;
        _marketRepository = marketRepository;
        _sdeUpdateService = sdeUpdateService;
        _haulingRateService = haulingRateService;
        InitializeNavigation();
        _ = TryRestoreSession();
        _ = LoadLastSyncTime();
        _ = ResolveUnknownTypes();
    }

    private async Task ResolveUnknownTypes()
    {
        if (_marketSyncService is null) return;

        try
        {
            await _marketSyncService.ResolveUnknownTypesAsync();
        }
        catch
        {
            // Non-critical — unknown items will be resolved on next startup
        }
    }

    private async Task LoadLastSyncTime()
    {
        if (_marketRepository is null) return;

        try
        {
            _lastSyncedAt = await Task.Run(() => _marketRepository.GetLatestSyncTimeAsync());
            UpdateLastSyncedText();
        }
        catch
        {
            // Non-critical — leave as "Never synced"
        }
    }

    private void UpdateLastSyncedText()
    {
        if (_lastSyncedAt is null)
        {
            LastSyncedText = "Never synced";
            return;
        }

        var local = _lastSyncedAt.Value.ToLocalTime();
        var elapsed = DateTimeOffset.UtcNow - _lastSyncedAt.Value;

        if (elapsed.TotalMinutes < 1)
        {
            LastSyncedText = "Synced just now";
        }
        else if (elapsed.TotalMinutes < 60)
        {
            LastSyncedText = $"Synced {(int)elapsed.TotalMinutes} min ago";
        }
        else if (elapsed.TotalHours < 24)
        {
            LastSyncedText = $"Synced {(int)elapsed.TotalHours}h ago";
        }
        else
        {
            LastSyncedText = $"Synced {local:MMM d, HH:mm}";
        }
    }

    private async Task TryRestoreSession()
    {
        try
        {
            StatusMessage = "Restoring session...";
            var result = await _authentication.TryRestoreSession();

            if (result is not null)
            {
                CharacterName = result.Name;
                _authenticatedCharacterId = result.CharacterId;
                IsAuthenticated = true;
                StatusMessage = $"Logged in as {result.Name}";
            }
            else
            {
                StatusMessage = "Ready";
            }
        }
        catch
        {
            StatusMessage = "Ready";
        }
    }

    private void InitializeNavigation()
    {
        _allNavigationItems.Add(new NavigationItem
        {
            Label = "Blueprints",
            IconGlyph = "\uE8A5",
            Factory = () => new BlueprintLibraryViewModel()
        });

        _allNavigationItems.Add(new NavigationItem
        {
            Label = "My Orders",
            RequiresAuthentication = true,
            Factory = () => new MyOrdersViewModel(_esi, _authenticatedCharacterId!.Value)
        });

        _allNavigationItems.Add(new NavigationItem
        {
            Label = "Structure Orders",
            RequiresAuthentication = true,
            Factory = () => _preferencesService is not null && _marketRepository is not null
                ? new StructureOrdersViewModel(_structureSettings, _preferencesService, _marketRepository, _marketSyncService)
                : throw new InvalidOperationException("StructureOrdersViewModel requires UserPreferencesService and StructureMarketRepository")
        });

        _allNavigationItems.Add(new NavigationItem
        {
            Label = "Market Compare",
            RequiresAuthentication = true,
            Factory = () => _preferencesService is not null && _marketRepository is not null
                ? new MarketComparisonViewModel(_structureSettings, _preferencesService, _marketRepository, _haulingRateService, _marketSyncService)
                : new MarketComparisonViewModel(_structureSettings, new UserPreferencesService(), _marketRepository!)
        });

        _allNavigationItems.Add(new NavigationItem
        {
            Label = "Hauling Rates",
            Factory = () => new HaulingRatesViewModel(
                _structureSettings,
                _haulingRateService ?? new HaulingRateService(new UserPreferencesService()))
        });

        _allNavigationItems.Add(new NavigationItem
        {
            Label = "Settings",
            Factory = () => _esi is not null && _authenticatedCharacterId is not null && _preferencesService is not null
                ? new SettingsViewModel(_structureSettings, _themeService, _preferencesService, _esi, _authenticatedCharacterId.Value, _sdeUpdateService)
                : new SettingsViewModel(_structureSettings, _themeService, _preferencesService ?? new UserPreferencesService(), _sdeUpdateService)
        });

        RefreshNavigationItems();
    }

    private void RefreshNavigationItems()
    {
        var selected = SelectedNavigationItem;
        NavigationItems.Clear();

        foreach (var item in _allNavigationItems.Where(i => !i.RequiresAuthentication || IsAuthenticated))
        {
            NavigationItems.Add(item);
        }

        if (selected is not null && NavigationItems.Contains(selected))
        {
            SelectedNavigationItem = selected;
        }
    }

    partial void OnIsAuthenticatedChanged(bool value)
    {
        RefreshNavigationItems();
    }

    partial void OnSelectedNavigationItemChanged(NavigationItem? value)
    {
        if (value is not null)
        {
            CurrentView = value.Factory();
            StatusMessage = value.Label;
        }
        else
        {
            CurrentView = null;
            StatusMessage = "Ready";
        }
    }

    [RelayCommand]
    private async Task HandleAuthentication()
    {
        try
        {
            StatusMessage = "Authenticating...";
            var result = await _authentication.Authenticate();

            if (result is not null)
            {
                CharacterName = result.Name;
                _authenticatedCharacterId = result.CharacterId;
                IsAuthenticated = true;
                StatusMessage = $"Logged in as {result.Name}";
            }
            else
            {
                StatusMessage = "Authentication cancelled";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Authentication failed: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task EsiSync()
    {
        if (_marketSyncService is null) return;

        // Check 30-minute cooldown
        if (_lastSyncedAt.HasValue)
        {
            var elapsed = DateTimeOffset.UtcNow - _lastSyncedAt.Value;
            if (elapsed < SyncCooldown)
            {
                var minutesAgo = (int)elapsed.TotalMinutes;
                var confirmed = ConfirmAction is not null && await ConfirmAction.Invoke(
                    "Sync Cooldown",
                    $"Last sync was {minutesAgo} minute{(minutesAgo == 1 ? "" : "s")} ago.\n\n" +
                    "ESI market data is cached for 5 minutes, so syncing more often " +
                    "than every 30 minutes provides little benefit.\n\n" +
                    "Sync anyway?");

                if (!confirmed) return;
            }
        }

        try
        {
            IsSyncing = true;
            SyncProgress = 0;
            StatusMessage = "Syncing ESI market data...";

            var syncProgress = new Progress<(double percent, string status)>(p =>
            {
                SyncProgress = p.percent;
                StatusMessage = p.status;
            });

            await _marketSyncService.SyncAllAsync(syncProgress);

            _lastSyncedAt = DateTimeOffset.UtcNow;
            UpdateLastSyncedText();
        }
        catch (Exception ex)
        {
            StatusMessage = $"Sync failed: {ex.Message}";
        }
        finally
        {
            IsSyncing = false;
        }
    }
}
