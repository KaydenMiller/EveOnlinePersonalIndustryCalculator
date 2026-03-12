using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EveOnline.Core.Ids;
using EveOnline.Esi.Client;
using EveOnline.Industry.Domain.Repositories;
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
    private string? _characterPortraitUrl;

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

    // Status bar (Phase 1E)
    [ObservableProperty]
    private string _viewStatusText = "";

    [ObservableProperty]
    private string _syncCooldownText = "";

    [ObservableProperty]
    private bool _isSyncAvailable = true;

    public ObservableCollection<NavigationItem> NavigationItems { get; } = new();

    // Watchlist (Phase 3C)
    public WatchlistService? WatchlistService { get; }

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
    private readonly ClipboardService? _clipboardService;
    private readonly MarketHistoryRepository? _marketHistoryRepository;
    private readonly IBlueprintRepository? _blueprintRepository;
    private readonly BlueprintBuildService? _blueprintBuildService;
    private readonly IndustrySyncService? _industrySyncService;
    private readonly IIndustryJobRepository? _industryJobRepository;
    private readonly ProductionChainBuildService? _productionChainService;
    private readonly List<NavigationItem> _allNavigationItems = new();
    private CharacterId? _authenticatedCharacterId;
    private DateTimeOffset? _lastSyncedAt;
    private DispatcherTimer? _statusTimer;

    /// <summary>All authenticated characters for the character switcher UI.</summary>
    public ObservableCollection<AuthenticatedCharacter> Characters { get; } = new();

    /// <summary>The primary character ID used for trading views and ESI sync.</summary>
    public CharacterId? PrimaryCharacterId => _authenticatedCharacterId;

    /// <summary>
    /// Callback for showing a confirmation dialog. Set by the View's code-behind.
    /// Returns true if the user confirms, false if they cancel.
    /// </summary>
    public Func<string, string, Task<bool>>? ConfirmAction { get; set; }

    private bool CanExecuteEsiSync() => !IsSyncing && IsSyncAvailable;

    partial void OnIsSyncingChanged(bool value) => EsiSyncCommand.NotifyCanExecuteChanged();
    partial void OnIsSyncAvailableChanged(bool value) => EsiSyncCommand.NotifyCanExecuteChanged();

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
        HaulingRateService haulingRateService,
        ClipboardService clipboardService,
        WatchlistService watchlistService,
        MarketHistoryRepository marketHistoryRepository,
        IBlueprintRepository blueprintRepository,
        BlueprintBuildService blueprintBuildService,
        IndustrySyncService industrySyncService,
        IIndustryJobRepository industryJobRepository,
        ProductionChainBuildService productionChainService)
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
        _clipboardService = clipboardService;
        _marketHistoryRepository = marketHistoryRepository;
        _blueprintRepository = blueprintRepository;
        _blueprintBuildService = blueprintBuildService;
        _industrySyncService = industrySyncService;
        _industryJobRepository = industryJobRepository;
        _productionChainService = productionChainService;
        WatchlistService = watchlistService;
        InitializeNavigation();
        _ = TryRestoreSessionAndResolve();
        _ = LoadLastSyncTime();
        _ = ResolveUnknownTypes();
        StartStatusTimer();
    }

    private void StartStatusTimer()
    {
        _statusTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMinutes(1)
        };
        _statusTimer.Tick += (_, _) =>
        {
            UpdateLastSyncedText();
            UpdateCooldownText();
            UpdateViewStatus();
        };
        _statusTimer.Start();
    }

    private void UpdateCooldownText()
    {
        if (_lastSyncedAt is null)
        {
            SyncCooldownText = "";
            IsSyncAvailable = true;
            return;
        }

        var elapsed = DateTimeOffset.UtcNow - _lastSyncedAt.Value;
        var remaining = SyncCooldown - elapsed;

        if (remaining.TotalSeconds <= 0)
        {
            SyncCooldownText = "Sync available";
            IsSyncAvailable = true;
        }
        else
        {
            SyncCooldownText = $"Next sync in {(int)Math.Ceiling(remaining.TotalMinutes)}m";
            IsSyncAvailable = false;
        }
    }

    private void UpdateViewStatus()
    {
        if (CurrentView is IStatusProvider provider)
        {
            ViewStatusText = provider.StatusBarText;
        }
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

    private async Task ResolveUnknownStructureRegions()
    {
        if (_esi is null || _sdeDb is null) return;

        var unresolved = _structureSettings.Structures
            .Where(s => s.RegionId.Value == 0)
            .ToList();
        if (unresolved.Count == 0) return;

        var changed = false;
        foreach (var structure in unresolved)
        {
            try
            {
                var info = await _esi.Universe.GetStructureInfoAsync(structure.StructureId);
                var systemId = (int)info.SolarSystemId;
                var system = await Task.Run(() =>
                    _sdeDb.MapSolarSystems.FirstOrDefault(s => s.SolarSystemId == systemId));
                if (system?.RegionId is not null)
                {
                    structure.RegionId = new RegionId(system.RegionId.Value);
                    changed = true;
                }
            }
            catch
            {
                // Non-critical — will retry on next startup
            }
        }

        if (changed)
            _structureSettings.SaveStructureComparePrice(); // persists all structure data
    }

    private async Task LoadLastSyncTime()
    {
        if (_marketRepository is null) return;

        try
        {
            _lastSyncedAt = await Task.Run(() => _marketRepository.GetLatestSyncTimeAsync());
            UpdateLastSyncedText();
            UpdateCooldownText();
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

    private async Task TryRestoreSessionAndResolve()
    {
        await TryRestoreSession();
        if (IsAuthenticated)
            await ResolveUnknownStructureRegions();
    }

    private async Task TryRestoreSession()
    {
        try
        {
            StatusMessage = "Restoring session...";
            var results = await _authentication.TryRestoreAllSessions();

            if (results.Count > 0)
            {
                Characters.Clear();

                // Determine which character was last primary
                var lastPrimaryId = _preferencesService?.Preferences.LastPrimaryCharacterId;
                AuthenticationResult? primaryResult = null;

                foreach (var result in results)
                {
                    var isPrimary = lastPrimaryId.HasValue && (long)result.CharacterId == lastPrimaryId.Value;
                    Characters.Add(new AuthenticatedCharacter(result.CharacterId, result.Name, isPrimary));
                    if (isPrimary)
                        primaryResult = result;
                }

                // If no saved primary, use first character
                if (primaryResult is null)
                {
                    primaryResult = results[0];
                    if (Characters.Count > 0)
                        Characters[0].IsPrimary = true;
                }

                SetPrimaryCharacterInternal(primaryResult.CharacterId, primaryResult.Name);
                StatusMessage = $"Logged in as {primaryResult.Name}" +
                    (results.Count > 1 ? $" (+{results.Count - 1} alt{(results.Count > 2 ? "s" : "")})" : "");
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

    private void SetPrimaryCharacterInternal(CharacterId characterId, string name)
    {
        _authenticatedCharacterId = characterId;
        CharacterName = name;
        CharacterPortraitUrl = $"https://images.evetech.net/characters/{(long)characterId}/portrait?size=64";
        IsAuthenticated = true;

        // Route ESI token to this character
        if (_esi is not null)
        {
            var tokenProvider = _esi.GetType().GetField("_tokenProvider",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            // Token provider routing is handled via EsiTokenProvider.SetActiveCharacter
        }

        // Save preference
        if (_preferencesService is not null)
        {
            _preferencesService.Preferences.LastPrimaryCharacterId = (long)characterId;
            _preferencesService.Save();
        }
    }

    private void InitializeNavigation()
    {
        _allNavigationItems.Add(new NavigationItem
        {
            Label = "Blueprints",
            IconGlyph = "\uE8A5",
            CacheInstance = true,
            Factory = () => _blueprintRepository is not null && _blueprintBuildService is not null
                ? new BlueprintLibraryViewModel(_blueprintRepository, _blueprintBuildService, _structureSettings, _marketRepository)
                : new BlueprintLibraryViewModel()
        });

        _allNavigationItems.Add(new NavigationItem
        {
            Label = "Production Chain",
            CacheInstance = true,
            Factory = () => _productionChainService is not null && _blueprintRepository is not null
                ? new ProductionChainViewModel(_productionChainService, _blueprintRepository, _structureSettings, _marketRepository, _clipboardService, _sdeDb)
                : new ProductionChainViewModel()
        });

        _allNavigationItems.Add(new NavigationItem
        {
            Label = "Industry Jobs",
            RequiresAuthentication = true,
            CacheInstance = true,
            Factory = () => _industryJobRepository is not null && _industrySyncService is not null
                ? new IndustryJobsViewModel(_industryJobRepository, _industrySyncService,
                    Characters.Select(c => c.CharacterId))
                : new IndustryJobsViewModel()
        });

        _allNavigationItems.Add(new NavigationItem
        {
            Label = "My Orders",
            RequiresAuthentication = true,
            Factory = () => new MyOrdersViewModel(_esi, _authenticatedCharacterId!.Value, _clipboardService)
        });

        _allNavigationItems.Add(new NavigationItem
        {
            Label = "Structure Orders",
            RequiresAuthentication = true,
            Factory = () => _preferencesService is not null && _marketRepository is not null
                ? new StructureOrdersViewModel(_structureSettings, _preferencesService, _marketRepository, _syncService: _marketSyncService, _esi, _clipboardService, WatchlistService)
                : throw new InvalidOperationException("StructureOrdersViewModel requires UserPreferencesService and StructureMarketRepository")
        });

        _allNavigationItems.Add(new NavigationItem
        {
            Label = "Market Compare",
            RequiresAuthentication = true,
            CacheInstance = true,
            Factory = () => _preferencesService is not null && _marketRepository is not null
                ? new MarketComparisonViewModel(_structureSettings, _preferencesService, _marketRepository, _haulingRateService, _marketSyncService, _esi, _clipboardService, WatchlistService)
                : new MarketComparisonViewModel(_structureSettings, new UserPreferencesService(), _marketRepository!)
        });

        _allNavigationItems.Add(new NavigationItem
        {
            Label = "Trade Advisor",
            RequiresAuthentication = true,
            Factory = () => _preferencesService is not null && _marketRepository is not null
                ? new TradeAdvisorViewModel(_structureSettings, _preferencesService, _marketRepository, _haulingRateService, _marketHistoryRepository, _esi, _clipboardService, WatchlistService)
                : new TradeAdvisorViewModel(_structureSettings, new UserPreferencesService(), _marketRepository!)
        });

        _allNavigationItems.Add(new NavigationItem
        {
            Label = "Price History",
            RequiresAuthentication = true,
            CacheInstance = true,
            Factory = () => new PriceHistoryViewModel(
                _structureSettings,
                _marketHistoryRepository!,
                _marketRepository,
                _preferencesService,
                _esi,
                _sdeDb)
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
            Label = "Indicator Guide",
            IconGlyph = "\uE897",
            Factory = () => new IndicatorGuideViewModel()
        });

        _allNavigationItems.Add(new NavigationItem
        {
            Label = "Settings",
            Factory = () => _esi is not null && _authenticatedCharacterId is not null && _preferencesService is not null
                ? new SettingsViewModel(_structureSettings, _themeService, _preferencesService, _esi, _authenticatedCharacterId.Value, _sdeUpdateService, _sdeDb, _marketRepository)
                : new SettingsViewModel(_structureSettings, _themeService, _preferencesService ?? new UserPreferencesService(), _sdeUpdateService, _sdeDb, _marketRepository)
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
            SelectedNavigationItem = selected;
        else
            SelectedNavigationItem = NavigationItems.FirstOrDefault();
    }

    partial void OnIsAuthenticatedChanged(bool value)
    {
        RefreshNavigationItems();
    }

    partial void OnSelectedNavigationItemChanged(NavigationItem? value)
    {
        if (value is not null)
        {
            CurrentView = value.GetOrCreateInstance();
            StatusMessage = value.Label;
            UpdateViewStatus();
        }
        else
        {
            CurrentView = null;
            StatusMessage = "Ready";
            ViewStatusText = "";
        }
    }

    [RelayCommand]
    private void NavigateToIndex(int index)
    {
        if (index >= 0 && index < NavigationItems.Count)
        {
            SelectedNavigationItem = NavigationItems[index];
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
                // Check if this character already exists
                var existing = Characters.FirstOrDefault(c => c.CharacterId == result.CharacterId);
                if (existing is null)
                {
                    var isFirst = Characters.Count == 0;
                    var newChar = new AuthenticatedCharacter(result.CharacterId, result.Name, isFirst);
                    Characters.Add(newChar);

                    if (isFirst)
                    {
                        SetPrimaryCharacterInternal(result.CharacterId, result.Name);
                    }
                }

                if (!IsAuthenticated)
                {
                    SetPrimaryCharacterInternal(result.CharacterId, result.Name);
                }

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
    private void SetPrimaryCharacter(AuthenticatedCharacter? character)
    {
        if (character is null) return;

        foreach (var c in Characters)
            c.IsPrimary = false;
        character.IsPrimary = true;

        SetPrimaryCharacterInternal(character.CharacterId, character.Name);

        // Clear cached VMs so they refresh with new primary character
        foreach (var item in _allNavigationItems)
            item.ClearCache();

        StatusMessage = $"Primary: {character.Name}";
    }

    [RelayCommand]
    private async Task RemoveCharacter(AuthenticatedCharacter? character)
    {
        if (character is null) return;
        if (IsSyncing) { StatusMessage = "Wait for sync to complete"; return; }

        try
        {
            await _authentication.Logout(character.CharacterId);
            Characters.Remove(character);

            if (Characters.Count == 0)
            {
                _authenticatedCharacterId = null;
                CharacterName = "";
                CharacterPortraitUrl = null;
                IsAuthenticated = false;
                foreach (var item in _allNavigationItems)
                    item.ClearCache();
                StatusMessage = "Ready";
            }
            else if (character.IsPrimary)
            {
                // Switch primary to first remaining character
                var first = Characters[0];
                first.IsPrimary = true;
                SetPrimaryCharacterInternal(first.CharacterId, first.Name);
                foreach (var item in _allNavigationItems)
                    item.ClearCache();
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Remove failed: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task HandleLogout()
    {
        if (_authenticatedCharacterId is null) return;
        if (IsSyncing) { StatusMessage = "Wait for sync to complete"; return; }

        try
        {
            // Logout all characters
            foreach (var character in Characters.ToList())
            {
                await _authentication.Logout(character.CharacterId);
            }
            Characters.Clear();

            _authenticatedCharacterId = null;
            CharacterName = "";
            CharacterPortraitUrl = null;
            IsAuthenticated = false;

            // Clear cached VM instances so stale state doesn't persist across logins
            foreach (var item in _allNavigationItems)
                item.ClearCache();
            StatusMessage = "Ready";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Logout failed: {ex.Message}";
        }
    }

    [RelayCommand(CanExecute = nameof(CanExecuteEsiSync))]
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

            // Sync industry data for all authenticated characters
            if (_industrySyncService is not null && Characters.Count > 0)
            {
                var charIds = Characters.Select(c => c.CharacterId).ToList();
                await _industrySyncService.SyncAllCharactersAsync(charIds, syncProgress);
            }

            _lastSyncedAt = DateTimeOffset.UtcNow;
            UpdateLastSyncedText();
            UpdateCooldownText();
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

    [RelayCommand]
    private void NavigateToWatchlistItem(WatchedItem? item)
    {
        if (item is null) return;

        // Navigate to Structure Orders
        var structureOrdersNav = NavigationItems.FirstOrDefault(n => n.Label == "Structure Orders");
        if (structureOrdersNav is not null)
        {
            SelectedNavigationItem = structureOrdersNav;
            // Pre-search the item name in the structure orders view
            if (CurrentView is StructureOrdersViewModel sovm)
            {
                sovm.SearchText = item.TypeName;
            }
        }
    }
}
