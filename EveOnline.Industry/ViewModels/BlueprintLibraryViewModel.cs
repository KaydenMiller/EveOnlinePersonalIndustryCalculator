using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EveOnline.Core.Ids;
using EveOnline.Industry.Domain.Aggregates;
using EveOnline.Industry.Domain.Repositories;
using EveOnline.Industry.Domain.Services;
using EveOnline.Industry.Domain.ValueObjects;
using EveOnline.Industry.Helpers;
using EveOnline.Industry.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace EveOnline.Industry.ViewModels;

public partial class BlueprintLibraryViewModel : ViewModelBase, IStatusProvider
{
    private readonly IBlueprintRepository _blueprintRepo;
    private readonly BlueprintBuildService _buildService;
    private readonly StructureSettingsService _structureSettings;
    private readonly IStructureMarketRepository? _marketRepo;
    private readonly IIndustryJobRepository? _industryJobRepo;
    private readonly IAssetRepository? _assetRepository;
    private readonly List<CharacterId> _characterIds = [];

    private readonly ILogger<BlueprintLibraryViewModel> _logger;
    private List<BlueprintSummary> _allBlueprints = [];
    private Dictionary<int, BlueprintOwnership> _ownershipLookup = new();
    private Dictionary<int, double> _priceCache = new();
    private CancellationTokenSource? _searchCts;

    // --- Observable Properties ---

    [ObservableProperty]
    private string? _searchText;

    [ObservableProperty]
    private bool _showOwnedOnly;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private bool _isSearching;

    [ObservableProperty]
    private bool _isCalculating;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private string? _statusText;

    [ObservableProperty]
    private IReadOnlyList<BlueprintCategoryNode> _categoryNodes = [];

    [ObservableProperty]
    private BlueprintCategoryNode? _selectedNode;

    [ObservableProperty]
    private BlueprintSummary? _selectedBlueprint;

    // --- Blueprint detail panel ---

    [ObservableProperty]
    private string? _selectedBlueprintName;

    [ObservableProperty]
    private string? _selectedBlueprintIconUrl;

    [ObservableProperty]
    private string? _selectedBlueprintCategory;

    [ObservableProperty]
    private string? _ownershipInfoText;

    // --- Build parameters ---

    [ObservableProperty]
    private int _meLevel = 10;

    [ObservableProperty]
    private int _teLevel = 20;

    [ObservableProperty]
    private int _runs = 1;

    [ObservableProperty]
    private int _selectedFacilityIndex;

    [ObservableProperty]
    private int _selectedRigIndex;

    [ObservableProperty]
    private int _selectedSecurityIndex;

    [ObservableProperty]
    private KnownStructure? _selectedStructure;

    // --- Build result ---

    [ObservableProperty]
    private BlueprintBuildResult? _buildResult;

    [ObservableProperty]
    private ObservableCollection<BomLine> _bomLines = [];

    // Cost summary
    [ObservableProperty]
    private string _materialCostText = "—";

    [ObservableProperty]
    private string _jobCostText = "—";

    [ObservableProperty]
    private string _totalCostText = "—";

    [ObservableProperty]
    private string _sellPriceText = "—";

    [ObservableProperty]
    private string _profitText = "—";

    [ObservableProperty]
    private string _iskPerHourText = "—";

    [ObservableProperty]
    private string _buildTimeText = "—";

    [ObservableProperty]
    private string _unitCostText = "—";

    // --- Static data for ComboBoxes ---

    public FacilityProfile[] Facilities { get; } = FacilityProfile.All;
    public string[] RigOptions { get; } = ["None", "T1 Rig", "T2 Rig"];
    public string[] SecurityOptions { get; } = ["Highsec", "Lowsec", "Nullsec"];
    public ObservableCollection<KnownStructure> Structures => _structureSettings.Structures;

    // IStatusProvider
    public string StatusBarText => StatusText ?? "";
    public event Action? StatusBarTextChanged;

    public BlueprintLibraryViewModel()
    {
        // Design-time constructor
        _blueprintRepo = null!;
        _buildService = null!;
        _structureSettings = new StructureSettingsService();
        _logger = NullLogger<BlueprintLibraryViewModel>.Instance;
    }

    public BlueprintLibraryViewModel(
        IBlueprintRepository blueprintRepo,
        BlueprintBuildService buildService,
        StructureSettingsService structureSettings,
        IStructureMarketRepository? marketRepo = null,
        IIndustryJobRepository? industryJobRepo = null,
        IAssetRepository? assetRepository = null,
        IEnumerable<CharacterId>? characterIds = null,
        ILogger<BlueprintLibraryViewModel>? logger = null)
    {
        _blueprintRepo = blueprintRepo;
        _buildService = buildService;
        _structureSettings = structureSettings;
        _marketRepo = marketRepo;
        _industryJobRepo = industryJobRepo;
        _assetRepository = assetRepository;
        _logger = logger ?? NullLogger<BlueprintLibraryViewModel>.Instance;
        if (characterIds is not null)
            _characterIds.AddRange(characterIds);

        // Auto-select default structure for price lookups
        if (structureSettings.DefaultStructure is not null)
            SelectedStructure = structureSettings.DefaultStructure;

        _ = LoadBlueprintsAsync();
    }

    // --- Property change handlers ---

    partial void OnSearchTextChanged(string? value)
    {
        _ = DebouncedSearchAsync();
    }

    partial void OnShowOwnedOnlyChanged(bool value)
    {
        _ = RebuildTreeAsync();
    }

    partial void OnSelectedNodeChanged(BlueprintCategoryNode? value)
    {
        if (value?.Blueprint is not null)
        {
            SelectedBlueprint = value.Blueprint;
            SelectedBlueprintName = value.Blueprint.ProductName ?? value.Blueprint.BlueprintName;
            SelectedBlueprintIconUrl = value.Blueprint.ProductTypeId.HasValue
                ? $"https://images.evetech.net/types/{value.Blueprint.ProductTypeId}/icon?size=64"
                : null;
            SelectedBlueprintCategory = value.Blueprint.CategoryPath;

            // Show ownership info and auto-fill ME/TE from owned blueprint
            if (value.Ownership.IsOwned)
            {
                OwnershipInfoText = value.Ownership.Summary;
                MeLevel = value.Ownership.BestMe;
                TeLevel = value.Ownership.BestTe;
            }
            else
            {
                OwnershipInfoText = "Not owned";
            }

            _ = CalculateBuildAsync();
        }
        else if (value is null)
        {
            ClearSelection();
        }
    }

    partial void OnMeLevelChanged(int value) => _ = CalculateBuildAsync();
    partial void OnTeLevelChanged(int value) => _ = CalculateBuildAsync();
    partial void OnRunsChanged(int value) => _ = CalculateBuildAsync();
    partial void OnSelectedFacilityIndexChanged(int value) => _ = CalculateBuildAsync();
    partial void OnSelectedRigIndexChanged(int value) => _ = CalculateBuildAsync();
    partial void OnSelectedSecurityIndexChanged(int value) => _ = CalculateBuildAsync();

    partial void OnSelectedStructureChanged(KnownStructure? value)
    {
        if (value is not null)
        {
            _ = LoadPricesAndRecalculateAsync();
        }
    }

    partial void OnStatusTextChanged(string? value)
    {
        StatusBarTextChanged?.Invoke();
    }

    /// <summary>
    /// Refreshes ownership data from the database and rebuilds the tree.
    /// Called when navigating to this view, so ownership reflects latest ESI sync.
    /// </summary>
    public async Task RefreshOwnershipAsync()
    {
        if (_industryJobRepo is null) return;

        try
        {
            var ownedBlueprints = await Task.Run(() => _industryJobRepo.GetBlueprintsAsync());
            var newLookup = ownedBlueprints
                .GroupBy(b => b.TypeId)
                .ToDictionary(
                    g => g.Key,
                    g => new BlueprintOwnership(g.ToList()));

            // Only rebuild if ownership data actually changed
            if (newLookup.Count != _ownershipLookup.Count ||
                !newLookup.Keys.All(k => _ownershipLookup.ContainsKey(k)))
            {
                _ownershipLookup = newLookup;
                await RebuildTreeAsync();

                var ownedCount = _ownershipLookup.Count;
                StatusText = ownedCount > 0
                    ? $"{_allBlueprints.Count:#,##0} blueprints ({ownedCount:#,##0} owned)"
                    : $"{_allBlueprints.Count:#,##0} blueprints";
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to refresh blueprint ownership");
        }
    }

    // --- Commands ---

    [RelayCommand]
    private async Task ExecuteSearch()
    {
        _searchCts?.Cancel();
        await RebuildTreeAsync();
    }

    [RelayCommand]
    private void ClearSearch()
    {
        SearchText = null;
    }

    [RelayCommand]
    private async Task Calculate()
    {
        await CalculateBuildAsync();
    }

    [RelayCommand]
    private void ToggleMakeOrBuy(BomLine? line)
    {
        if (line is null || !line.IsBuildable) return;

        // Toggle the make/buy status
        // We rebuild with new decisions since BomLine is immutable for consistency
        _ = CalculateBuildAsync(toggleTypeId: line.TypeId);
    }

    // --- Private methods ---

    private async Task LoadBlueprintsAsync()
    {
        if (_blueprintRepo is null) return;

        try
        {
            IsLoading = true;
            StatusText = "Loading blueprints...";

            // Load SDE blueprints and owned blueprints in parallel
            var sdeTask = Task.Run(() => _blueprintRepo.GetAllBlueprintSummariesAsync());
            var ownedTask = _industryJobRepo is not null
                ? Task.Run(() => _industryJobRepo.GetBlueprintsAsync())
                : Task.FromResult(new List<CharacterBlueprint>());

            await Task.WhenAll(sdeTask, ownedTask);

            _allBlueprints = sdeTask.Result
                .Where(b => b.HasManufacturing && b.ProductName is not null)
                .ToList();

            // Build ownership lookup by blueprint TypeId
            var ownedBlueprints = ownedTask.Result;
            _ownershipLookup = ownedBlueprints
                .GroupBy(b => b.TypeId)
                .ToDictionary(
                    g => g.Key,
                    g => new BlueprintOwnership(g.ToList()));

            await RebuildTreeAsync();

            var ownedCount = _ownershipLookup.Count;
            StatusText = ownedCount > 0
                ? $"{_allBlueprints.Count:#,##0} blueprints ({ownedCount:#,##0} owned)"
                : $"{_allBlueprints.Count:#,##0} blueprints";

            // Load prices if a structure is selected
            if (SelectedStructure is not null)
                await LoadPricesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load blueprints");
            ErrorMessage = $"Failed to load blueprints: {ex.Message}";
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
        if (_allBlueprints.Count == 0)
        {
            CategoryNodes = [];
            return;
        }

        IsSearching = true;
        try
        {
            var searchText = SearchText;
            var showOwnedOnly = ShowOwnedOnly;
            var ownership = _ownershipLookup;

            // Filter to owned-only if toggle is on
            var blueprints = showOwnedOnly
                ? _allBlueprints.Where(b => ownership.ContainsKey(b.BlueprintTypeId)).ToList()
                : _allBlueprints;

            var (tree, searchStatusText) = await Task.Run(() =>
            {
                if (string.IsNullOrWhiteSpace(searchText))
                    return (BlueprintCategoryNode.BuildTree(blueprints, ownership), (string?)null);

                var tokens = searchText.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                var (resultTree, totalMatches) = BlueprintCategoryNode.BuildFilteredTree(
                    blueprints, tokens, SearchHelpers.FuzzyMatch, maxResults: 200,
                    ownershipLookup: ownership);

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
        finally
        {
            if (!token.IsCancellationRequested)
                IsSearching = false;
        }
    }

    private readonly Dictionary<int, MakeOrBuy> _makeOrBuyDecisions = new();

    private async Task CalculateBuildAsync(int? toggleTypeId = null)
    {
        if (SelectedBlueprint is null || _buildService is null) return;

        try
        {
            IsCalculating = true;

            if (toggleTypeId.HasValue)
            {
                if (_makeOrBuyDecisions.TryGetValue(toggleTypeId.Value, out var current))
                    _makeOrBuyDecisions[toggleTypeId.Value] = current == MakeOrBuy.Buy ? MakeOrBuy.Make : MakeOrBuy.Buy;
                else
                    _makeOrBuyDecisions[toggleTypeId.Value] = MakeOrBuy.Make;
            }

            var facility = Facilities[Math.Clamp(SelectedFacilityIndex, 0, Facilities.Length - 1)];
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

            var blueprintTypeId = SelectedBlueprint.BlueprintTypeId;
            var runs = Math.Max(1, Runs);
            var me = Math.Clamp(MeLevel, 0, 10);
            var te = Math.Clamp(TeLevel, 0, 20);

            // Capture price cache for thread safety
            var prices = _priceCache;
            double? PriceProvider(int typeId) =>
                prices.TryGetValue(typeId, out var price) ? price : null;

            // Load material quantities from inventory when available
            Dictionary<int, long>? materialOnHand = null;
            if (_assetRepository is not null && _characterIds.Count > 0)
            {
                var quantities = new Dictionary<int, long>();
                foreach (var charId in _characterIds)
                {
                    var charQty = await _assetRepository.GetMaterialQuantitiesAsync(charId);
                    foreach (var (typeId, qty) in charQty)
                    {
                        quantities.TryGetValue(typeId, out var existing);
                        quantities[typeId] = existing + qty;
                    }
                }
                materialOnHand = quantities;
            }

            var result = await Task.Run(() =>
                _buildService.CalculateAsync(
                    blueprintTypeId, runs, me, te, facility, rig, security,
                    PriceProvider, _makeOrBuyDecisions, materialOnHand: materialOnHand));

            if (result is null)
            {
                ErrorMessage = "Blueprint has no manufacturing activity";
                return;
            }

            BuildResult = result;
            BomLines = new ObservableCollection<BomLine>(result.FlatBom);

            // Update cost summary
            MaterialCostText = result.MaterialCost.ToString("N0");
            JobCostText = result.JobCost.ToString("N0");
            TotalCostText = result.TotalCost.ToString("N0");
            SellPriceText = result.SellPrice?.ToString("N0") ?? "—";
            ProfitText = result.Profit?.ToString("N0") ?? "—";
            IskPerHourText = result.IskPerHour?.ToString("N0") ?? "—";
            UnitCostText = result.UnitCost.ToString("N0");
            BuildTimeText = FormatTimeSpan(result.BuildTime);
            ErrorMessage = null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Blueprint calculation failed");
            ErrorMessage = $"Calculation failed: {ex.Message}";
        }
        finally
        {
            IsCalculating = false;
        }
    }

    private async Task LoadPricesAndRecalculateAsync()
    {
        await LoadPricesAsync();
        if (SelectedBlueprint is not null)
            await CalculateBuildAsync();
    }

    private async Task LoadPricesAsync()
    {
        if (_marketRepo is null || SelectedStructure is null) return;

        try
        {
            var structureId = SelectedStructure.StructureId;
            var hasData = await Task.Run(() => _marketRepo.HasData(structureId));
            if (!hasData) return;

            var summaries = await Task.Run(() => _marketRepo.GetItemSummariesAsync(structureId));

            var newPriceCache = new Dictionary<int, double>();
            foreach (var summary in summaries)
            {
                if (summary.BestSellPrice.HasValue)
                    newPriceCache[(int)summary.TypeId] = summary.BestSellPrice.Value;
            }

            _priceCache = newPriceCache;
        }
        catch
        {
            // Non-critical — calculations will show "—" for prices
        }
    }

    private void ClearSelection()
    {
        SelectedBlueprint = null;
        SelectedBlueprintName = null;
        SelectedBlueprintIconUrl = null;
        SelectedBlueprintCategory = null;
        OwnershipInfoText = null;
        BuildResult = null;
        BomLines = [];
        _makeOrBuyDecisions.Clear();
        MaterialCostText = "—";
        JobCostText = "—";
        TotalCostText = "—";
        SellPriceText = "—";
        ProfitText = "—";
        IskPerHourText = "—";
        BuildTimeText = "—";
        UnitCostText = "—";
    }

    private static string FormatTimeSpan(TimeSpan ts)
    {
        if (ts.TotalDays >= 1)
            return $"{(int)ts.TotalDays}d {ts.Hours}h {ts.Minutes}m";
        if (ts.TotalHours >= 1)
            return $"{(int)ts.TotalHours}h {ts.Minutes}m";
        return $"{(int)ts.TotalMinutes}m {ts.Seconds}s";
    }
}
