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

    public ObservableCollection<NavigationItem> NavigationItems { get; } = new();

    private readonly EsiClient _esi;
    private readonly AuthenticationService _authentication;
    private readonly StructureSettingsService _structureSettings;
    private readonly ThemeService _themeService;
    private readonly EveOnlineDbContext _sdeDb;
    private readonly UserPreferencesService? _preferencesService;
    private readonly MarketSyncService? _marketSyncService;
    private readonly StructureMarketRepository? _marketRepository;
    private readonly List<NavigationItem> _allNavigationItems = new();
    private CharacterId? _authenticatedCharacterId;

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
        StructureMarketRepository marketRepository)
    {
        _esi = esi;
        _authentication = authentication;
        _structureSettings = structureSettings;
        _sdeDb = sdeDb;
        _themeService = themeService;
        _preferencesService = preferencesService;
        _marketSyncService = marketSyncService;
        _marketRepository = marketRepository;
        InitializeNavigation();
        _ = TryRestoreSession();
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
                ? new StructureOrdersViewModel(_esi, _structureSettings, _sdeDb, _preferencesService, _marketRepository, _marketSyncService)
                : new StructureOrdersViewModel(_esi, _structureSettings, _sdeDb)
        });

        _allNavigationItems.Add(new NavigationItem
        {
            Label = "Market Compare",
            RequiresAuthentication = true,
            Factory = () => _preferencesService is not null && _marketRepository is not null
                ? new MarketComparisonViewModel(_structureSettings, _preferencesService, _marketRepository, _marketSyncService)
                : new MarketComparisonViewModel(_structureSettings, new UserPreferencesService(), _marketRepository!)
        });

        _allNavigationItems.Add(new NavigationItem
        {
            Label = "Settings",
            Factory = () => _esi is not null && _authenticatedCharacterId is not null
                ? new SettingsViewModel(_structureSettings, _themeService, _esi, _authenticatedCharacterId.Value)
                : new SettingsViewModel(_structureSettings, _themeService)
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
