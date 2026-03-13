using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EveOnline.Industry.Domain.Repositories;
using EveOnline.Industry.Domain.ValueObjects;
using EveOnline.Industry.Helpers;
using EveOnline.Industry.Infrastructure.Local.Persistance;
using EveOnline.Industry.Services;
using EveOnline.Industry.StaticData.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace EveOnline.Industry.ViewModels;

public partial class ProductionChainViewModel : ViewModelBase, IStatusProvider
{
    private readonly ProductionChainBuildService _chainService;
    private readonly IBlueprintRepository _blueprintRepo;
    private readonly StructureSettingsService _structureSettings;
    private readonly StructureMarketRepository? _marketRepo;
    private readonly ClipboardService? _clipboardService;
    private readonly EveOnlineDbContext? _sdeDb;

    private List<BlueprintSummary> _allProducts = [];
    private Dictionary<int, double> _priceCache = new();
    private Dictionary<int, double> _volumeCache = new();
    private Dictionary<int, MakeOrBuy> _makeOrBuyDecisions = new();
    private CancellationTokenSource? _searchCts;

    // --- Product Browser (TreeView) ---

    [ObservableProperty]
    private string? _searchText;

    [ObservableProperty]
    private bool _isProductBrowserOpen;

    [ObservableProperty]
    private IReadOnlyList<BlueprintCategoryNode> _categoryNodes = [];

    [ObservableProperty]
    private BlueprintCategoryNode? _selectedNode;

    [ObservableProperty]
    private string? _selectedProductName;

    // --- Parameters ---

    [ObservableProperty]
    private int _quantity = 1;

    [ObservableProperty]
    private int _meLevel = 10;

    [ObservableProperty]
    private int _teLevel = 20;

    [ObservableProperty]
    private int _selectedFacilityIndex;

    [ObservableProperty]
    private int _selectedRigIndex;

    [ObservableProperty]
    private int _selectedSecurityIndex;

    [ObservableProperty]
    private KnownStructure? _selectedStructure;

    // --- State ---

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private bool _isCalculating;

    [ObservableProperty]
    private string? _statusText;

    // --- Result ---

    [ObservableProperty]
    private ProductionChain? _chainResult;

    [ObservableProperty]
    private IReadOnlyList<ProductionChainNode> _chainNodes = [];

    [ObservableProperty]
    private IReadOnlyList<ShoppingListItem> _shoppingList = [];

    [ObservableProperty]
    private ProductionChainNode? _selectedChainNode;

    // --- Summary ---

    [ObservableProperty]
    private string _totalBuildCostText = "—";

    [ObservableProperty]
    private string _totalBuyCostText = "—";

    [ObservableProperty]
    private string _savedByBuildingText = "—";

    [ObservableProperty]
    private string _totalBuildTimeText = "—";

    [ObservableProperty]
    private string _totalVolumeText = "—";

    [ObservableProperty]
    private string _shoppingListTotalText = "—";

    // --- Static data for ComboBoxes ---

    public FacilityProfile[] Facilities { get; } = FacilityProfile.All;
    public string[] RigOptions { get; } = ["None", "T1 Rig", "T2 Rig"];
    public string[] SecurityOptions { get; } = ["Highsec", "Lowsec", "Nullsec"];
    public ObservableCollection<KnownStructure> Structures => _structureSettings.Structures;

    // IStatusProvider
    public string StatusBarText => StatusText ?? "";
    public event Action? StatusBarTextChanged;

    public ProductionChainViewModel()
    {
        _chainService = null!;
        _blueprintRepo = null!;
        _structureSettings = new StructureSettingsService();
    }

    public ProductionChainViewModel(
        ProductionChainBuildService chainService,
        IBlueprintRepository blueprintRepo,
        StructureSettingsService structureSettings,
        StructureMarketRepository? marketRepo = null,
        ClipboardService? clipboardService = null,
        EveOnlineDbContext? sdeDb = null)
    {
        _chainService = chainService;
        _blueprintRepo = blueprintRepo;
        _structureSettings = structureSettings;
        _marketRepo = marketRepo;
        _clipboardService = clipboardService;
        _sdeDb = sdeDb;

        if (structureSettings.DefaultStructure is not null)
            SelectedStructure = structureSettings.DefaultStructure;

        _ = LoadProductsAsync();
    }

    partial void OnStatusTextChanged(string? value) => StatusBarTextChanged?.Invoke();

    partial void OnSearchTextChanged(string? value)
    {
        _ = DebouncedSearchAsync();
    }

    partial void OnSelectedNodeChanged(BlueprintCategoryNode? value)
    {
        if (value?.Blueprint is not null)
        {
            SelectedProductName = value.Blueprint.ProductName ?? value.Blueprint.BlueprintName;
            IsProductBrowserOpen = false;
            _ = Calculate();
        }
    }

    partial void OnSelectedStructureChanged(KnownStructure? value)
    {
        if (value is not null)
            _ = LoadPricesAsync();
    }

    [RelayCommand]
    private void ToggleProductBrowser()
    {
        IsProductBrowserOpen = !IsProductBrowserOpen;
    }

    private async Task LoadProductsAsync()
    {
        if (_blueprintRepo is null) return;

        try
        {
            IsLoading = true;
            StatusText = "Loading products...";

            _allProducts = await Task.Run(() => _blueprintRepo.GetAllBlueprintSummariesAsync());

            // Filter to only blueprints with manufacturing products
            _allProducts = _allProducts
                .Where(b => b.HasManufacturing && b.ProductName is not null)
                .ToList();

            await RebuildTreeAsync();
            StatusText = $"{_allProducts.Count:#,##0} buildable products loaded";
        }
        catch (Exception ex)
        {
            StatusText = $"Error loading products: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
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
        }
        catch (TaskCanceledException) { }
    }

    private async Task RebuildTreeAsync(CancellationToken token = default)
    {
        if (_allProducts.Count == 0)
        {
            CategoryNodes = [];
            return;
        }

        try
        {
            var searchText = SearchText;
            var blueprints = _allProducts;

            var (tree, searchStatusText) = await Task.Run(() =>
            {
                if (string.IsNullOrWhiteSpace(searchText))
                    return (BlueprintCategoryNode.BuildTree(blueprints), (string?)null);

                var tokens = searchText.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                var (resultTree, totalMatches) = BlueprintCategoryNode.BuildFilteredTree(
                    blueprints, tokens, SearchHelpers.FuzzyMatch, maxResults: 200);

                string? status = totalMatches > 200
                    ? $"Showing 200 of {totalMatches:#,##0} matches — narrow your search"
                    : $"{totalMatches:#,##0} matches";

                return (resultTree, status);
            }, token);

            if (token.IsCancellationRequested) return;

            CategoryNodes = tree;

            if (searchStatusText is not null)
                StatusText = searchStatusText;
        }
        catch (TaskCanceledException) { }
    }

    [RelayCommand]
    private void ExecuteSearch()
    {
        _searchCts?.Cancel();
        _ = RebuildTreeAsync();
    }

    [RelayCommand]
    private void ClearSearch()
    {
        SearchText = null;
    }

    [RelayCommand]
    private async Task Calculate()
    {
        if (_chainService is null) return;

        // Find selected product from tree node or by name
        BlueprintSummary? product = SelectedNode?.Blueprint;
        if (product is null && !string.IsNullOrWhiteSpace(SelectedProductName))
        {
            product = _allProducts.FirstOrDefault(p =>
                string.Equals(p.ProductName, SelectedProductName, StringComparison.OrdinalIgnoreCase));
        }

        if (product?.ProductTypeId is null)
        {
            StatusText = "Select a product from the browser first";
            return;
        }

        try
        {
            IsCalculating = true;
            StatusText = "Calculating production chain...";

            // Ensure prices are loaded
            if (_priceCache.Count == 0 && _marketRepo is not null && SelectedStructure is not null)
                await LoadPricesAsync();

            // Load volumes if needed
            if (_volumeCache.Count == 0)
                await LoadVolumesAsync();

            // Get facility/rig/security
            var facility = Facilities[SelectedFacilityIndex];
            var rig = SelectedRigIndex switch
            {
                1 => RigBonus.T1,
                2 => RigBonus.T2,
                _ => RigBonus.None
            };
            var security = SelectedSecurityIndex switch
            {
                1 => SecurityLevel.Lowsec,
                2 => SecurityLevel.Nullsec,
                _ => SecurityLevel.Highsec
            };

            var result = await Task.Run(() =>
                _chainService.CalculateChainAsync(
                    product.ProductTypeId.Value,
                    Quantity,
                    MeLevel,
                    TeLevel,
                    facility,
                    rig,
                    security,
                    typeId => _priceCache.TryGetValue(typeId, out var p) ? p : null,
                    typeId => _volumeCache.GetValueOrDefault(typeId, 0.01),
                    _makeOrBuyDecisions));

            if (result is null)
            {
                StatusText = "No manufacturing blueprint found for this product";
                return;
            }

            ChainResult = result;
            ChainNodes = result.FlatNodes;
            ShoppingList = result.ShoppingList;

            // Update summary
            TotalBuildCostText = result.TotalBuildCost.ToString("N0") + " ISK";
            TotalBuyCostText = result.TotalBuyCost.ToString("N0") + " ISK";
            SavedByBuildingText = result.SavedByBuilding.ToString("N0") + " ISK";
            TotalBuildTimeText = FormatBuildTime(result.TotalBuildTime);
            TotalVolumeText = result.TotalVolume.ToString("N1") + " m³";
            ShoppingListTotalText = result.ShoppingList.Sum(i => i.TotalCost).ToString("N0") + " ISK";

            StatusText = $"Chain: {result.FlatNodes.Count} nodes, {result.ShoppingList.Count} items to buy";
        }
        catch (Exception ex)
        {
            StatusText = $"Error: {ex.Message}";
        }
        finally
        {
            IsCalculating = false;
        }
    }

    [RelayCommand]
    private void ToggleMakeOrBuy(ProductionChainNode? node)
    {
        if (node is null) return;

        var current = _makeOrBuyDecisions.TryGetValue(node.TypeId, out var d) ? d : MakeOrBuy.Buy;
        _makeOrBuyDecisions[node.TypeId] = current == MakeOrBuy.Buy ? MakeOrBuy.Make : MakeOrBuy.Buy;

        _ = Calculate();
    }

    [RelayCommand]
    private void SetAllMake()
    {
        if (ChainResult is null) return;

        foreach (var node in ChainResult.FlatNodes.Where(n => n.ActivityType == ChainActivityType.Buy))
        {
            _makeOrBuyDecisions[node.TypeId] = MakeOrBuy.Make;
        }

        _ = Calculate();
    }

    [RelayCommand]
    private void SetAllBuy()
    {
        _makeOrBuyDecisions.Clear();
        _ = Calculate();
    }

    [RelayCommand]
    private async Task CopyShoppingList()
    {
        if (_clipboardService is null || ShoppingList.Count == 0) return;

        var lines = ShoppingList.Select(i =>
            $"{i.TypeName}\t{i.Quantity}\t{i.UnitPrice:N2}\t{i.TotalCost:N2}\t{i.TotalVolume:N1}");
        var header = "Item\tQuantity\tUnit Price\tTotal Cost\tVolume m³";
        var text = header + "\n" + string.Join("\n", lines);

        await _clipboardService.CopyCellAsync(text);
        StatusText = $"Copied {ShoppingList.Count} items to clipboard";
    }

    private async Task LoadPricesAsync()
    {
        if (_marketRepo is null || SelectedStructure is null) return;

        try
        {
            var structureId = SelectedStructure.StructureId;
            var summaries = await Task.Run(() =>
                _marketRepo.GetItemSummariesAsync(structureId));

            _priceCache = summaries.ToDictionary(
                s => (int)s.TypeId,
                s => s.BestSellPrice ?? 0);
        }
        catch
        {
            // Non-critical — prices will show as 0
        }
    }

    private async Task LoadVolumesAsync()
    {
        if (_sdeDb is null) return;

        try
        {
            _volumeCache = await Task.Run(() =>
                _sdeDb.InvTypes
                    .AsNoTracking()
                    .Where(t => t.Volume != null)
                    .ToDictionary(t => t.TypeId, t => (double)t.Volume!));
        }
        catch
        {
            // Non-critical — volumes will show as 0.01
        }
    }

    private static string FormatBuildTime(TimeSpan time)
    {
        if (time.TotalDays >= 1)
            return $"{(int)time.TotalDays}d {time.Hours}h {time.Minutes}m";
        if (time.TotalHours >= 1)
            return $"{(int)time.TotalHours}h {time.Minutes}m";
        if (time.TotalMinutes >= 1)
            return $"{(int)time.TotalMinutes}m {time.Seconds}s";
        return $"{time.Seconds}s";
    }
}
