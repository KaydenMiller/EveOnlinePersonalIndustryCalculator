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
using EveOnline.Industry.Services;
using EveOnline.Industry.StaticData.Infrastructure;
using InvMarketGroup = EveOnline.Industry.StaticData.Infrastructure.Entities.InvMarketGroup;
using Microsoft.EntityFrameworkCore;

namespace EveOnline.Industry.ViewModels;

public class MarketOrderRow
{
    public MarketOrder Order { get; }
    public string TypeName { get; }

    /// <summary>Top-level market category, e.g. "Ammunition &amp; Charges". Used as the outer group key.</summary>
    public string RootCategory { get; }

    /// <summary>Sub-path below the root, e.g. "Frequency Crystals / Standard Crystals / Small". Used as the inner group key.</summary>
    public string SubPath { get; }

    /// <summary>Leaf market group name shown in the Category column, e.g. "Small".</summary>
    public string LeafCategory { get; }

    public string IconUrl => $"https://images.evetech.net/types/{Order.MarketGroupId.Value}/icon?size=32";

    public int Duration => Order.Duration;
    public bool IsBuyOrder => Order.IsBuyOrder;
    public DateTimeOffset IssuedAtDate => Order.IssuedAtDate;
    public long LocationId => Order.LocationId.Value;
    public double PerUnitPrice => Order.PerUnitPrice;
    public string Range => Order.Range.ToString();
    public long VolumeRemaining => Order.VolumeRemaining;
    public long VolumeTotal => Order.VolumeTotal;

    public MarketOrderRow(MarketOrder order, string typeName, string[] pathSegments)
    {
        Order = order;
        TypeName = typeName;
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

    public StructureOrdersViewModel(EsiClient esi, StructureSettingsService structureSettings, EveOnlineDbContext sdeDb, UserPreferencesService preferencesService)
    {
        _esi = esi;
        _structureSettings = structureSettings;
        _sdeDb = sdeDb;
        _preferencesService = preferencesService;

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

            // Build grouped/sorted view: root category (outer) → sub-path (inner)
            var view = new DataGridCollectionView(Orders);
            view.GroupDescriptions.Add(new DataGridPathGroupDescription(nameof(MarketOrderRow.RootCategory)));
            view.GroupDescriptions.Add(new DataGridPathGroupDescription(nameof(MarketOrderRow.SubPath)));
            view.SortDescriptions.Add(DataGridSortDescription.FromPath(nameof(MarketOrderRow.RootCategory), ListSortDirection.Ascending));
            view.SortDescriptions.Add(DataGridSortDescription.FromPath(nameof(MarketOrderRow.SubPath), ListSortDirection.Ascending));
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
}
