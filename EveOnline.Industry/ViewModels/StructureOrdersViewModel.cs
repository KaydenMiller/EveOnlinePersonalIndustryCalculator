using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Collections;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EveOnline.Esi.Client;
using EveOnline.Esi.Client.Endpoints.Market.Models;
using EveOnline.Industry.Domain.Aggregates.Market;
using EveOnline.Industry.Infrastructure.Local.Persistance;
using EveOnline.Industry.Services;
using EveOnline.Industry.StaticData.Infrastructure;
using InvMarketGroup = EveOnline.Industry.StaticData.Infrastructure.Entities.InvMarketGroup;
using Microsoft.EntityFrameworkCore;

namespace EveOnline.Industry.ViewModels;

public class MarketOrderRow
{
    public string TypeName { get; }

    /// <summary>Top-level market category, e.g. "Ammunition &amp; Charges". Used as the outer group key.</summary>
    public string RootCategory { get; }

    /// <summary>Sub-path below the root, e.g. "Frequency Crystals / Standard Crystals / Small". Used as the inner group key.</summary>
    public string SubPath { get; }

    /// <summary>Leaf market group name shown in the Category column, e.g. "Small".</summary>
    public string LeafCategory { get; }

    public long TypeId { get; }
    public string IconUrl { get; }
    public int Duration { get; }
    public bool IsBuyOrder { get; }
    public DateTimeOffset IssuedAtDate { get; }
    public long LocationId { get; }
    public double PerUnitPrice { get; }
    public string Range { get; }
    public long VolumeRemaining { get; }
    public long VolumeTotal { get; }

    /// <summary>Construct from ESI MarketOrder (single-page browsing fallback).</summary>
    public MarketOrderRow(MarketOrder order, string typeName, string[] pathSegments)
    {
        TypeName = typeName;
        TypeId = order.MarketGroupId.Value;
        IconUrl = $"https://images.evetech.net/types/{order.MarketGroupId.Value}/icon?size=32";
        Duration = order.Duration;
        IsBuyOrder = order.IsBuyOrder;
        IssuedAtDate = order.IssuedAtDate;
        LocationId = order.LocationId.Value;
        PerUnitPrice = order.PerUnitPrice;
        Range = order.Range.ToString();
        VolumeRemaining = order.VolumeRemaining;
        VolumeTotal = order.VolumeTotal;
        RootCategory = pathSegments.Length > 0 ? pathSegments[0] : "Unknown";
        SubPath = pathSegments.Length > 1
            ? string.Join(" / ", pathSegments.Skip(1))
            : RootCategory;
        LeafCategory = pathSegments.Length > 0 ? pathSegments[^1] : "Unknown";
    }

    /// <summary>Construct from persisted domain entities (loaded from DB).</summary>
    public MarketOrderRow(OrderInfo order, MarketItem item)
    {
        TypeName = item.TypeName;
        TypeId = item.TypeId;
        IconUrl = $"https://images.evetech.net/types/{item.TypeId}/icon?size=32";
        Duration = order.Duration;
        IsBuyOrder = order.IsBuyOrder;
        IssuedAtDate = order.IssuedAt;
        LocationId = order.LocationId;
        PerUnitPrice = order.Price;
        Range = order.Range;
        VolumeRemaining = order.VolumeRemaining;
        VolumeTotal = order.VolumeTotal;

        var pathSegments = item.CategoryPath;
        RootCategory = pathSegments.Length > 0 ? pathSegments[0] : "Unknown";
        SubPath = pathSegments.Length > 1
            ? string.Join(" / ", pathSegments.Skip(1))
            : RootCategory;
        LeafCategory = pathSegments.Length > 0 ? pathSegments[^1] : "Unknown";
    }
}

public partial class StructureOrdersViewModel : ViewModelBase
{
    private readonly EsiClient _esi;
    private readonly StructureSettingsService _structureSettings;
    private readonly EveOnlineDbContext _sdeDb;
    private readonly UserPreferencesService? _preferencesService;
    private readonly MarketSyncService? _syncService;
    private readonly StructureMarketRepository? _repository;

    private Dictionary<int, InvMarketGroup>? _marketGroups;
    private readonly Dictionary<int, string[]> _pathSegmentsCache = new();

    [ObservableProperty]
    private KnownStructure? _selectedStructure;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private int _currentPage = 1;

    [ObservableProperty]
    private DataGridCollectionView? _ordersView;

    [ObservableProperty]
    private string? _searchText;

    /// <summary>
    /// True when showing synced data (all pages); hides pagination controls.
    /// </summary>
    [ObservableProperty]
    private bool _isShowingSyncedData;

    [ObservableProperty] private bool _showIconColumn = true;
    [ObservableProperty] private bool _showCategoryColumn = true;
    [ObservableProperty] private bool _showItemColumn = true;
    [ObservableProperty] private bool _showBuyColumn = true;
    [ObservableProperty] private bool _showPriceColumn = true;
    [ObservableProperty] private bool _showRemainColumn = true;
    [ObservableProperty] private bool _showTotalColumn = true;
    [ObservableProperty] private bool _showRangeColumn = true;
    [ObservableProperty] private bool _showIssuedColumn = true;
    [ObservableProperty] private bool _showDaysColumn = true;

    public ObservableCollection<MarketOrderRow> Orders { get; } = new();

    public ObservableCollection<KnownStructure> Structures => _structureSettings.Structures;

    public StructureOrdersViewModel(EsiClient esi, StructureSettingsService structureSettings, EveOnlineDbContext sdeDb)
    {
        _esi = esi;
        _structureSettings = structureSettings;
        _sdeDb = sdeDb;
    }

    public StructureOrdersViewModel(
        EsiClient esi,
        StructureSettingsService structureSettings,
        EveOnlineDbContext sdeDb,
        UserPreferencesService preferencesService,
        StructureMarketRepository repository,
        MarketSyncService? syncService = null)
    {
        _esi = esi;
        _structureSettings = structureSettings;
        _sdeDb = sdeDb;
        _preferencesService = preferencesService;
        _repository = repository;
        _syncService = syncService;

        var prefs = preferencesService.Preferences;
        _showIconColumn = prefs.ShowIconColumn;
        _showCategoryColumn = prefs.ShowCategoryColumn;
        _showItemColumn = prefs.ShowItemColumn;
        _showBuyColumn = prefs.ShowBuyColumn;
        _showPriceColumn = prefs.ShowPriceColumn;
        _showRemainColumn = prefs.ShowRemainColumn;
        _showTotalColumn = prefs.ShowTotalColumn;
        _showRangeColumn = prefs.ShowRangeColumn;
        _showIssuedColumn = prefs.ShowIssuedColumn;
        _showDaysColumn = prefs.ShowDaysColumn;

        if (syncService is not null)
        {
            syncService.SyncCompleted += OnSyncCompleted;
        }

        // Auto-select the default structure (triggers OnSelectedStructureChanged → LoadOrders)
        if (structureSettings.DefaultStructure is not null)
        {
            SelectedStructure = structureSettings.DefaultStructure;
        }
    }

    private void OnSyncCompleted()
    {
        // Reload orders from the synced data
        if (SelectedStructure is not null)
        {
            LoadOrdersCommand.Execute(null);
        }
    }

    partial void OnShowIconColumnChanged(bool value) => SaveColumnPreferences();
    partial void OnShowCategoryColumnChanged(bool value) => SaveColumnPreferences();
    partial void OnShowItemColumnChanged(bool value) => SaveColumnPreferences();
    partial void OnShowBuyColumnChanged(bool value) => SaveColumnPreferences();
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
        prefs.ShowIconColumn = ShowIconColumn;
        prefs.ShowCategoryColumn = ShowCategoryColumn;
        prefs.ShowItemColumn = ShowItemColumn;
        prefs.ShowBuyColumn = ShowBuyColumn;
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
        OrdersView?.Refresh();
    }

    partial void OnSelectedStructureChanged(KnownStructure? value)
    {
        CurrentPage = 1;
        if (value is not null)
        {
            LoadOrdersCommand.Execute(null);
        }
    }

    [RelayCommand]
    private async Task LoadOrders()
    {
        if (SelectedStructure is null)
            return;

        try
        {
            IsLoading = true;
            ErrorMessage = null;
            OrdersView = null;
            Orders.Clear();

            // Try loading from persisted DB data first
            var market = _repository is not null
                ? await _repository.GetByStructureId(SelectedStructure.StructureId)
                : null;

            if (market is not null)
            {
                // Load from persisted domain entities
                IsShowingSyncedData = true;

                foreach (var item in market.Items)
                {
                    foreach (var order in item.Orders)
                    {
                        Orders.Add(new MarketOrderRow(order, item));
                    }
                }
            }
            else
            {
                // Fallback: single-page API call for non-synced browsing
                IsShowingSyncedData = false;

                List<MarketOrder> rawOrders;
                if (SelectedStructure.LocationType == MarketLocationType.NpcStation)
                {
                    var regionOrders = await _esi.Market.ListOrdersInRegion(
                        SelectedStructure.RegionId,
                        OrderType.All,
                        typeId: null,
                        CurrentPage);

                    rawOrders = regionOrders
                        .Where(o => o.LocationId.Value == SelectedStructure.StructureId.Value)
                        .Cast<MarketOrder>()
                        .ToList();
                }
                else
                {
                    var orders = await _esi.Market.ListStructureOrders(SelectedStructure.StructureId, CurrentPage);
                    rawOrders = orders.ToList();
                }

                // Resolve type names and market group IDs from the SDE
                var typeIds = rawOrders
                    .Select(o => (int)o.MarketGroupId.Value)
                    .Distinct()
                    .ToList();

                var typeInfos = await _sdeDb.InvTypes
                    .Where(t => typeIds.Contains(t.TypeId))
                    .Select(t => new { t.TypeId, t.TypeName, t.MarketGroupId })
                    .ToDictionaryAsync(t => t.TypeId);

                await EnsureMarketGroupsLoaded();

                foreach (var order in rawOrders)
                {
                    var typeId = (int)order.MarketGroupId.Value;
                    var info = typeInfos.GetValueOrDefault(typeId);
                    var name = info?.TypeName ?? $"Unknown ({typeId})";
                    var mgId = info?.MarketGroupId;
                    var pathSegments = mgId.HasValue ? GetPathSegments(mgId.Value) : ["Unknown"];
                    Orders.Add(new MarketOrderRow(order, name, pathSegments));
                }
            }

            // Build grouped/sorted view: root category (outer) → sub-path (inner)
            var view = new DataGridCollectionView(Orders);
            view.GroupDescriptions.Add(new DataGridPathGroupDescription(nameof(MarketOrderRow.RootCategory)));
            view.GroupDescriptions.Add(new DataGridPathGroupDescription(nameof(MarketOrderRow.SubPath)));
            view.SortDescriptions.Add(DataGridSortDescription.FromPath(nameof(MarketOrderRow.RootCategory), ListSortDirection.Ascending));
            view.SortDescriptions.Add(DataGridSortDescription.FromPath(nameof(MarketOrderRow.SubPath), ListSortDirection.Ascending));
            view.Filter = FilterOrder;
            OrdersView = view;
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Failed to load orders: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task NextPage()
    {
        CurrentPage++;
        await LoadOrders();
    }

    [RelayCommand]
    private async Task PreviousPage()
    {
        if (CurrentPage > 1)
        {
            CurrentPage--;
            await LoadOrders();
        }
    }

    private async Task EnsureMarketGroupsLoaded()
    {
        if (_marketGroups is not null) return;
        _marketGroups = await _sdeDb.InvMarketGroups
            .AsNoTracking()
            .ToDictionaryAsync(g => g.MarketGroupId);
    }

    private string[] GetPathSegments(int marketGroupId)
    {
        if (_pathSegmentsCache.TryGetValue(marketGroupId, out var cached))
            return cached;

        var parts = new List<string>();
        var current = _marketGroups!.GetValueOrDefault(marketGroupId);
        while (current is not null)
        {
            parts.Add(current.MarketGroupName ?? "Unknown");
            current = current.ParentGroupId is not null
                ? _marketGroups.GetValueOrDefault(current.ParentGroupId.Value)
                : null;
        }

        parts.Reverse();
        var segments = parts.ToArray();
        _pathSegmentsCache[marketGroupId] = segments;
        return segments;
    }

    private bool FilterOrder(object obj)
    {
        if (string.IsNullOrWhiteSpace(SearchText))
            return true;

        if (obj is not MarketOrderRow row)
            return false;

        // Split search into tokens — every token must fuzzy-match at least one field
        var tokens = SearchText.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        foreach (var token in tokens)
        {
            if (!FuzzyMatch(row.TypeName, token) &&
                !FuzzyMatch(row.LeafCategory, token) &&
                !FuzzyMatch(row.RootCategory, token) &&
                !FuzzyMatch(row.SubPath, token))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Fuzzy subsequence match — checks whether all characters in <paramref name="pattern"/>
    /// appear in <paramref name="text"/> in order. Case-insensitive.
    /// </summary>
    private static bool FuzzyMatch(string text, string pattern)
    {
        var ti = 0;
        var pi = 0;
        var textSpan = text.AsSpan();
        var patternSpan = pattern.AsSpan();

        while (ti < textSpan.Length && pi < patternSpan.Length)
        {
            if (char.ToLowerInvariant(textSpan[ti]) == char.ToLowerInvariant(patternSpan[pi]))
                pi++;
            ti++;
        }

        return pi == patternSpan.Length;
    }
}
