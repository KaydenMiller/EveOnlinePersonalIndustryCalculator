using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EveOnline.Esi.Client;
using EveOnline.Industry.Helpers;
using EveOnline.Industry.Infrastructure.Local.Persistance;
using EveOnline.Industry.Services;

namespace EveOnline.Industry.ViewModels;

public partial class StructureOrdersViewModel : ViewModelBase, IStatusProvider
{
    private readonly StructureSettingsService _structureSettings;
    private readonly UserPreferencesService? _preferencesService;
    private readonly MarketSyncService? _syncService;
    private readonly StructureMarketRepository? _repository;
    private readonly EsiClient? _esi;
    private readonly ClipboardService? _clipboardService;
    private readonly WatchlistService? _watchlistService;

    // Full flat list for tree building and search/filter
    private List<MarketItemSummaryRow> _itemSummaries = new();
    private CancellationTokenSource? _searchCts;

    // Named filter field references for reading values
    private readonly FilterField _minSellPrice;
    private readonly FilterField _maxSellPrice;
    private readonly FilterField _minBuyPrice;
    private readonly FilterField _maxBuyPrice;
    private readonly FilterField _minSellVolume;
    private readonly FilterField _maxSellVolume;
    private readonly FilterField _minBuyVolume;
    private readonly FilterField _maxBuyVolume;
    private readonly FilterToggle _hideNoSell;
    private readonly FilterToggle _hideNoBuy;

    [ObservableProperty]
    private KnownStructure? _selectedStructure;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private string? _searchText;

    [ObservableProperty]
    private MarketItemSummaryRow? _selectedItem;

    [ObservableProperty]
    private MarketCategoryNode? _selectedNode;

    [ObservableProperty]
    private bool _isSearching;

    [ObservableProperty]
    private bool _isLoadingOrders;

    [ObservableProperty]
    private bool _hasSyncedData;

    [ObservableProperty]
    private string? _statusText;

    // Data freshness (Phase 2C)
    [ObservableProperty]
    private string? _dataFreshnessText;

    [ObservableProperty]
    private string _dataFreshnessColor = "Gray";

    // Item summary panel (Phase 2E)
    [ObservableProperty]
    private string? _selectedItemIconUrl;

    [ObservableProperty]
    private string? _selectedItemName;

    [ObservableProperty]
    private string? _selectedItemCategory;

    [ObservableProperty]
    private string? _spreadText;

    [ObservableProperty]
    private string? _sellVolumeText;

    [ObservableProperty]
    private string? _buyVolumeText;

    [ObservableProperty]
    private string? _bestSellText;

    [ObservableProperty]
    private string? _bestBuyText;

    [ObservableProperty]
    private string? _volumeM3Text;

    // Order detail column visibility
    [ObservableProperty] private bool _showPriceColumn = true;
    [ObservableProperty] private bool _showRemainColumn = true;
    [ObservableProperty] private bool _showTotalColumn = true;
    [ObservableProperty] private bool _showRangeColumn = true;
    [ObservableProperty] private bool _showIssuedColumn = true;
    [ObservableProperty] private bool _showDaysColumn = true;

    // Search history (Phase 3E)
    public ObservableCollection<string> RecentSearches { get; } = new();

    public MarketFilterPanelViewModel FilterPanel { get; }

    [ObservableProperty]
    private IReadOnlyList<MarketCategoryNode> _categoryNodes = [];

    public ObservableCollection<OrderDetailRow> SellOrders { get; } = new();
    public ObservableCollection<OrderDetailRow> BuyOrders { get; } = new();

    public ObservableCollection<KnownStructure> Structures => _structureSettings.Structures;

    // IStatusProvider
    public string StatusBarText => StatusText ?? "";
    public event Action? StatusBarTextChanged;

    public StructureOrdersViewModel(
        StructureSettingsService structureSettings,
        UserPreferencesService preferencesService,
        StructureMarketRepository repository,
        MarketSyncService? _syncService = null,
        EsiClient? esi = null,
        ClipboardService? clipboardService = null,
        WatchlistService? watchlistService = null)
    {
        _structureSettings = structureSettings;
        _preferencesService = preferencesService;
        _repository = repository;
        this._syncService = _syncService;
        _esi = esi;
        _clipboardService = clipboardService;
        _watchlistService = watchlistService;

        var prefs = preferencesService.Preferences;
        _showPriceColumn = prefs.ShowPriceColumn;
        _showRemainColumn = prefs.ShowRemainColumn;
        _showTotalColumn = prefs.ShowTotalColumn;
        _showRangeColumn = prefs.ShowRangeColumn;
        _showIssuedColumn = prefs.ShowIssuedColumn;
        _showDaysColumn = prefs.ShowDaysColumn;

        // Load search history
        foreach (var term in prefs.RecentSearches)
            RecentSearches.Add(term);

        // Build filter fields
        _minSellPrice = new FilterField("Min", "e.g. 1000");
        _maxSellPrice = new FilterField("Max", "e.g. 1000000");
        _minBuyPrice = new FilterField("Min", "e.g. 500");
        _maxBuyPrice = new FilterField("Max", "e.g. 500000");
        _minSellVolume = new FilterField("Min", "e.g. 100");
        _maxSellVolume = new FilterField("Max", "e.g. 10000");
        _minBuyVolume = new FilterField("Min", "e.g. 100");
        _maxBuyVolume = new FilterField("Max", "e.g. 10000");
        _hideNoSell = new FilterToggle("Hide items with no sell orders");
        _hideNoBuy = new FilterToggle("Hide items with no buy orders");

        // Organize into groups
        FilterPanel = new MarketFilterPanelViewModel();
        FilterPanel.Groups.Add(new FilterGroup("Sell Price", _minSellPrice, _maxSellPrice));
        FilterPanel.Groups.Add(new FilterGroup("Buy Price", _minBuyPrice, _maxBuyPrice));
        FilterPanel.Groups.Add(new FilterGroup("Sell Volume", _minSellVolume, _maxSellVolume));
        FilterPanel.Groups.Add(new FilterGroup("Buy Volume", _minBuyVolume, _maxBuyVolume));
        FilterPanel.Toggles.Add(_hideNoSell);
        FilterPanel.Toggles.Add(_hideNoBuy);

        FilterPanel.Applied += OnFiltersApplied;
        FilterPanel.Cleared += OnFiltersCleared;

        // Load saved filter settings
        var filters = prefs.OrdersFilters;
        _minSellPrice.Text = filters.MinSellPrice?.ToString(CultureInfo.InvariantCulture);
        _maxSellPrice.Text = filters.MaxSellPrice?.ToString(CultureInfo.InvariantCulture);
        _minBuyPrice.Text = filters.MinBuyPrice?.ToString(CultureInfo.InvariantCulture);
        _maxBuyPrice.Text = filters.MaxBuyPrice?.ToString(CultureInfo.InvariantCulture);
        _minSellVolume.Text = filters.MinSellVolume?.ToString(CultureInfo.InvariantCulture);
        _maxSellVolume.Text = filters.MaxSellVolume?.ToString(CultureInfo.InvariantCulture);
        _minBuyVolume.Text = filters.MinBuyVolume?.ToString(CultureInfo.InvariantCulture);
        _maxBuyVolume.Text = filters.MaxBuyVolume?.ToString(CultureInfo.InvariantCulture);
        _hideNoSell.IsChecked = filters.HideNoSellOrders;
        _hideNoBuy.IsChecked = filters.HideNoBuyOrders;

        if (_syncService is not null)
        {
            _syncService.SyncCompleted += OnSyncCompleted;
        }

        // Auto-select the default structure (triggers OnSelectedStructureChanged → LoadItems)
        if (structureSettings.DefaultStructure is not null)
        {
            SelectedStructure = structureSettings.DefaultStructure;
        }
    }

    private async void OnFiltersApplied()
    {
        SaveFilterSettings();
        await RebuildTreeAsync();
        UpdateFilteredStatus();
    }

    private async void OnFiltersCleared()
    {
        SaveFilterSettings();
        await RebuildTreeAsync();
        UpdateFilteredStatus();
    }

    private void OnSyncCompleted()
    {
        if (SelectedStructure is not null)
        {
            LoadItemsCommand.Execute(null);
        }
    }

    partial void OnShowPriceColumnChanged(bool value) => SaveColumnPreferences();
    partial void OnShowRemainColumnChanged(bool value) => SaveColumnPreferences();
    partial void OnShowTotalColumnChanged(bool value) => SaveColumnPreferences();
    partial void OnShowRangeColumnChanged(bool value) => SaveColumnPreferences();
    partial void OnShowIssuedColumnChanged(bool value) => SaveColumnPreferences();
    partial void OnShowDaysColumnChanged(bool value) => SaveColumnPreferences();

    private void SaveColumnPreferences()
    {
        if (_preferencesService is null) return;

        var prefs = _preferencesService.Preferences;
        prefs.ShowPriceColumn = ShowPriceColumn;
        prefs.ShowRemainColumn = ShowRemainColumn;
        prefs.ShowTotalColumn = ShowTotalColumn;
        prefs.ShowRangeColumn = ShowRangeColumn;
        prefs.ShowIssuedColumn = ShowIssuedColumn;
        prefs.ShowDaysColumn = ShowDaysColumn;
        _preferencesService.Save();
    }

    partial void OnSearchTextChanged(string? value)
    {
        _ = DebouncedSearchAsync();
    }

    private async Task DebouncedSearchAsync()
    {
        _searchCts?.Cancel();
        _searchCts = new CancellationTokenSource();
        var token = _searchCts.Token;

        try
        {
            await Task.Delay(1000, token);
            await RebuildTreeAsync(token);
            if (!token.IsCancellationRequested)
                UpdateFilteredStatus();
        }
        catch (TaskCanceledException) { }
    }

    [RelayCommand]
    private async Task ExecuteSearch()
    {
        _searchCts?.Cancel();
        SaveSearchTerm(SearchText);
        await RebuildTreeAsync();
        UpdateFilteredStatus();
    }

    private void SaveSearchTerm(string? term)
    {
        if (string.IsNullOrWhiteSpace(term) || _preferencesService is null) return;

        var trimmed = term.Trim();
        RecentSearches.Remove(trimmed);
        RecentSearches.Insert(0, trimmed);
        while (RecentSearches.Count > 20)
            RecentSearches.RemoveAt(RecentSearches.Count - 1);

        _preferencesService.Preferences.RecentSearches = RecentSearches.ToList();
        _preferencesService.Save();
    }

    partial void OnSelectedStructureChanged(KnownStructure? value)
    {
        if (value is not null)
        {
            LoadItemsCommand.Execute(null);
        }
    }

    partial void OnSelectedNodeChanged(MarketCategoryNode? value)
    {
        if (value?.Item is not null)
        {
            SelectedItem = value.Item;
            UpdateItemSummary(value.Item);
            LoadOrdersForTypeCommand.Execute(null);
        }
        else if (value is null)
        {
            SelectedItem = null;
            ClearItemSummary();
            SellOrders.Clear();
            BuyOrders.Clear();
        }
    }

    private void UpdateItemSummary(MarketItemSummaryRow item)
    {
        SelectedItemIconUrl = $"https://images.evetech.net/types/{item.TypeId}/icon?size=64";
        SelectedItemName = item.TypeName;
        SelectedItemCategory = item.Category;
        BestSellText = item.BestSellPrice?.ToString("N2") ?? "—";
        BestBuyText = item.BestBuyPrice?.ToString("N2") ?? "—";
        SellVolumeText = item.TotalSellVolume.ToString("N0");
        BuyVolumeText = item.TotalBuyVolume.ToString("N0");
        VolumeM3Text = item.Volume?.ToString("N2") ?? "—";

        if (item.BestSellPrice is > 0 && item.BestBuyPrice.HasValue)
        {
            var spread = (item.BestSellPrice.Value - item.BestBuyPrice.Value) / item.BestSellPrice.Value * 100.0;
            SpreadText = $"{spread:N1}%";
        }
        else
        {
            SpreadText = "—";
        }
    }

    private void ClearItemSummary()
    {
        SelectedItemIconUrl = null;
        SelectedItemName = null;
        SelectedItemCategory = null;
        BestSellText = null;
        BestBuyText = null;
        SellVolumeText = null;
        BuyVolumeText = null;
        SpreadText = null;
        VolumeM3Text = null;
    }

    partial void OnStatusTextChanged(string? value)
    {
        StatusBarTextChanged?.Invoke();
    }

    private void SaveFilterSettings()
    {
        if (_preferencesService is null) return;

        var filters = _preferencesService.Preferences.OrdersFilters;
        filters.MinSellPrice = _minSellPrice.AsDouble();
        filters.MaxSellPrice = _maxSellPrice.AsDouble();
        filters.MinBuyPrice = _minBuyPrice.AsDouble();
        filters.MaxBuyPrice = _maxBuyPrice.AsDouble();
        filters.MinSellVolume = _minSellVolume.AsLong();
        filters.MaxSellVolume = _maxSellVolume.AsLong();
        filters.MinBuyVolume = _minBuyVolume.AsLong();
        filters.MaxBuyVolume = _maxBuyVolume.AsLong();
        filters.HideNoSellOrders = _hideNoSell.IsChecked;
        filters.HideNoBuyOrders = _hideNoBuy.IsChecked;
        _preferencesService.Save();
    }

    [RelayCommand]
    private async Task LoadItems()
    {
        if (SelectedStructure is null || _repository is null)
            return;

        try
        {
            IsLoading = true;
            ErrorMessage = null;
            CategoryNodes = [];
            _itemSummaries = new List<MarketItemSummaryRow>();
            SellOrders.Clear();
            BuyOrders.Clear();
            SelectedItem = null;
            SelectedNode = null;
            ClearItemSummary();

            // Capture structure ID before going to background thread
            var structureId = SelectedStructure.StructureId;

            // Run the SQL query and DTO→Row mapping on the thread pool.
            var rows = await Task.Run(async () =>
            {
                var hasData = await _repository.HasData(structureId);
                if (!hasData)
                    return null;

                var summaries = await _repository.GetItemSummariesAsync(structureId);
                return summaries.Select(dto => new MarketItemSummaryRow(dto)).ToList();
            });

            if (rows is null)
            {
                HasSyncedData = false;
                StatusText = "No synced data for this structure. Use the Sync button to download market data.";
                return;
            }

            HasSyncedData = true;
            StatusText = null;
            _itemSummaries = rows;

            await RebuildTreeAsync();
            UpdateFilteredStatus();
            await UpdateDataFreshness();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Failed to load items: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task UpdateDataFreshness()
    {
        if (_repository is null || SelectedStructure is null) return;

        try
        {
            var syncTime = await Task.Run(() => _repository.GetLatestSyncTimeAsync());
            if (syncTime.HasValue)
            {
                var elapsed = DateTimeOffset.UtcNow - syncTime.Value;
                if (elapsed.TotalMinutes < 5)
                {
                    DataFreshnessText = "Data from just now";
                    DataFreshnessColor = "Gray";
                }
                else if (elapsed.TotalMinutes < 60)
                {
                    DataFreshnessText = $"Data from {(int)elapsed.TotalMinutes} min ago";
                    DataFreshnessColor = "Gray";
                }
                else if (elapsed.TotalHours < 4)
                {
                    DataFreshnessText = $"Data from {(int)elapsed.TotalHours}h ago";
                    DataFreshnessColor = "Orange";
                }
                else
                {
                    DataFreshnessText = $"Data from {(int)elapsed.TotalHours}h ago";
                    DataFreshnessColor = "Red";
                }
            }
        }
        catch
        {
            // Non-critical
        }
    }

    private List<MarketItemSummaryRow> ApplyItemFilters(List<MarketItemSummaryRow> items)
    {
        var minSell = _minSellPrice.AsDouble();
        var maxSell = _maxSellPrice.AsDouble();
        var minBuy = _minBuyPrice.AsDouble();
        var maxBuy = _maxBuyPrice.AsDouble();
        var minSellVol = _minSellVolume.AsLong();
        var maxSellVol = _maxSellVolume.AsLong();
        var minBuyVol = _minBuyVolume.AsLong();
        var maxBuyVol = _maxBuyVolume.AsLong();

        // Excluded items
        var excluded = _preferencesService?.Preferences.ExcludedTypeIds;

        var hasAnyFilter = minSell.HasValue || maxSell.HasValue
            || minBuy.HasValue || maxBuy.HasValue
            || minSellVol.HasValue || maxSellVol.HasValue
            || minBuyVol.HasValue || maxBuyVol.HasValue
            || _hideNoSell.IsChecked || _hideNoBuy.IsChecked
            || (excluded is not null && excluded.Count > 0);

        if (!hasAnyFilter)
            return items;

        return items.Where(item =>
        {
            if (excluded is not null && excluded.Contains(item.TypeId))
                return false;

            if (_hideNoSell.IsChecked && item.SellOrderCount == 0)
                return false;
            if (_hideNoBuy.IsChecked && item.BuyOrderCount == 0)
                return false;

            if (minSell.HasValue && (!item.BestSellPrice.HasValue || item.BestSellPrice.Value < minSell.Value))
                return false;
            if (maxSell.HasValue && (!item.BestSellPrice.HasValue || item.BestSellPrice.Value > maxSell.Value))
                return false;

            if (minBuy.HasValue && (!item.BestBuyPrice.HasValue || item.BestBuyPrice.Value < minBuy.Value))
                return false;
            if (maxBuy.HasValue && (!item.BestBuyPrice.HasValue || item.BestBuyPrice.Value > maxBuy.Value))
                return false;

            if (minSellVol.HasValue && item.TotalSellVolume < minSellVol.Value)
                return false;
            if (maxSellVol.HasValue && item.TotalSellVolume > maxSellVol.Value)
                return false;

            if (minBuyVol.HasValue && item.TotalBuyVolume < minBuyVol.Value)
                return false;
            if (maxBuyVol.HasValue && item.TotalBuyVolume > maxBuyVol.Value)
                return false;

            return true;
        }).ToList();
    }

    private async Task RebuildTreeAsync(CancellationToken token = default)
    {
        if (_itemSummaries.Count == 0)
        {
            CategoryNodes = [];
            return;
        }

        IsSearching = true;
        try
        {
            var searchText = SearchText;
            var items = _itemSummaries;

            // Filter and build tree on background thread to avoid blocking UI
            var (tree, searchStatusText) = await Task.Run(() =>
            {
                var filtered = ApplyItemFilters(items);

                if (string.IsNullOrWhiteSpace(searchText))
                    return (MarketCategoryNode.BuildTree(filtered), (string?)null);

                var tokens = searchText.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                var (resultTree, totalMatches) = MarketCategoryNode.BuildFilteredTree(
                    filtered, tokens, SearchHelpers.FuzzyMatch, maxResults: 200);

                string? status = totalMatches > 200
                    ? $"Showing 200 of {totalMatches:#,##0} matches — narrow your search"
                    : null;

                return (resultTree, status);
            }, token);

            if (token.IsCancellationRequested) return;

            // Single property swap — TreeView rebinds once instead of per-item notifications
            CategoryNodes = tree;

            if (searchStatusText is not null)
                StatusText = searchStatusText;
        }
        catch (TaskCanceledException) { }
        finally
        {
            if (!token.IsCancellationRequested)
                IsSearching = false;
        }
    }

    private void UpdateFilteredStatus()
    {
        if (_itemSummaries.Count == 0)
            return;

        var filtered = ApplyItemFilters(_itemSummaries);
        if (filtered.Count < _itemSummaries.Count)
        {
            StatusText = $"{filtered.Count:#,##0} of {_itemSummaries.Count:#,##0} item types shown (filtered)";
        }
        else
        {
            StatusText = $"{_itemSummaries.Count:#,##0} item types loaded";
        }
    }

    [RelayCommand]
    private async Task LoadOrdersForType()
    {
        if (SelectedStructure is null || SelectedItem is null || _repository is null)
            return;

        try
        {
            IsLoadingOrders = true;
            SellOrders.Clear();
            BuyOrders.Clear();

            var structureId = SelectedStructure.StructureId;
            var typeId = SelectedItem.TypeId;

            // Run SQL on thread pool to avoid blocking UI
            var (sells, buys) = await Task.Run(async () =>
            {
                var orders = await _repository.GetOrdersForTypeAsync(structureId, typeId);
                var s = new List<OrderDetailRow>();
                var b = new List<OrderDetailRow>();
                foreach (var dto in orders)
                {
                    var row = new OrderDetailRow(dto);
                    if (row.IsBuyOrder)
                        b.Add(row);
                    else
                        s.Add(row);
                }
                return (s, b);
            });

            foreach (var row in sells)
                SellOrders.Add(row);
            foreach (var row in buys)
                BuyOrders.Add(row);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Failed to load orders: {ex.Message}";
        }
        finally
        {
            IsLoadingOrders = false;
        }
    }

    // Context menu commands

    [RelayCommand]
    private async Task CopyPrice(OrderDetailRow? row)
    {
        if (row is null || _clipboardService is null) return;
        await _clipboardService.CopyCellAsync(row.Price.ToString("N2"));
    }

    [RelayCommand]
    private async Task CopyOrderRow(OrderDetailRow? row)
    {
        if (row is null || _clipboardService is null) return;
        await _clipboardService.CopyRowAsync(KeyBindingHelper.FormatOrderRow(row));
    }

    [RelayCommand]
    private async Task CopyAllSellOrders()
    {
        if (_clipboardService is null) return;
        await _clipboardService.CopyGridAsync(SellOrders.Select(KeyBindingHelper.FormatOrderRow));
    }

    [RelayCommand]
    private async Task CopyAllBuyOrders()
    {
        if (_clipboardService is null) return;
        await _clipboardService.CopyGridAsync(BuyOrders.Select(KeyBindingHelper.FormatOrderRow));
    }

    [RelayCommand]
    private async Task OpenMarketInGame()
    {
        if (SelectedItem is null || _esi is null) return;
        await _esi.Ui.OpenMarketDetailsAsync((int)SelectedItem.TypeId);
    }

    [RelayCommand]
    private async Task ShowInfoInGame()
    {
        if (SelectedItem is null || _esi is null) return;
        await _esi.Ui.OpenInfoWindowAsync((int)SelectedItem.TypeId);
    }

    [RelayCommand]
    private void ExcludeItem()
    {
        if (SelectedItem is null || _preferencesService is null) return;

        var typeId = SelectedItem.TypeId;
        if (!_preferencesService.Preferences.ExcludedTypeIds.Contains(typeId))
        {
            _preferencesService.Preferences.ExcludedTypeIds.Add(typeId);
            _preferencesService.Save();
            _ = RebuildTreeAsync();
            UpdateFilteredStatus();
        }
    }

    [RelayCommand]
    private void AddToWatchlist()
    {
        if (SelectedItem is null || _watchlistService is null) return;
        _watchlistService.Add(SelectedItem.TypeId, SelectedItem.TypeName);
    }

    [RelayCommand]
    private void RemoveFromWatchlist()
    {
        if (SelectedItem is null || _watchlistService is null) return;
        _watchlistService.Remove(SelectedItem.TypeId);
    }

    [RelayCommand]
    private void ClearSearch()
    {
        SearchText = null;
    }
}
