using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Collections;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EveOnline.Esi.Client;
using EveOnline.Industry.Domain.Services;
using EveOnline.Industry.Domain.ValueObjects;
using EveOnline.Industry.Helpers;
using EveOnline.Industry.Infrastructure.Local.Persistance;
using EveOnline.Industry.Services;

namespace EveOnline.Industry.ViewModels;

public record SortColumnOption(string DisplayName, string? PropertyName)
{
    public override string ToString() => DisplayName;
}

public partial class MarketComparisonViewModel : ViewModelBase, IStatusProvider
{
    private readonly StructureSettingsService _structureSettings;
    private readonly UserPreferencesService _preferencesService;
    private readonly StructureMarketRepository _repository;
    private readonly MarketSyncService? _syncService;
    private readonly HaulingRateService? _haulingRateService;
    private readonly EsiClient? _esi;
    private readonly ClipboardService? _clipboardService;
    private readonly WatchlistService? _watchlistService;

    private CancellationTokenSource? _searchCts;

    // Per-structure price comparison type
    private PriceCompareType _sourcePriceType;
    private PriceCompareType _destPriceType;

    // Named filter field references
    private readonly FilterField _minSellPrice;
    private readonly FilterField _maxSellPrice;
    private readonly FilterField _minSourceVolume;
    private readonly FilterField _maxSourceVolume;
    private readonly FilterField _minDestVolume;
    private readonly FilterField _maxDestVolume;
    private readonly FilterField _minMargin;
    private readonly FilterField _maxMargin;
    private readonly FilterField _minMarginPercent;
    private readonly FilterField _maxMarginPercent;
    private readonly FilterField _minVolume;
    private readonly FilterField _maxVolume;
    private readonly FilterField _maxResults;

    [ObservableProperty]
    private KnownStructure? _sourceStructure;

    [ObservableProperty]
    private KnownStructure? _destStructure;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private string? _statusText;

    [ObservableProperty]
    private DataGridCollectionView? _resultsView;

    [ObservableProperty]
    private string? _searchText;

    [ObservableProperty]
    private MarketComparisonRow? _selectedRow;

    // Data freshness (Phase 2C)
    [ObservableProperty]
    private string? _sourceFreshnessText;

    [ObservableProperty]
    private string? _destFreshnessText;

    // Price type labels (updated when structures change)
    [ObservableProperty]
    private string _sourcePriceLabel = "Sell Orders";

    [ObservableProperty]
    private string _destPriceLabel = "Sell Orders";

    // Column visibility
    [ObservableProperty] private bool _showIconColumn = true;
    [ObservableProperty] private bool _showCategoryColumn = true;
    [ObservableProperty] private bool _showItemColumn = true;
    [ObservableProperty] private bool _showSourceSellColumn = true;
    [ObservableProperty] private bool _showSourceBuyColumn = true;
    [ObservableProperty] private bool _showSourceVolumeColumn = true;
    [ObservableProperty] private bool _showDestSellColumn = true;
    [ObservableProperty] private bool _showDestBuyColumn = true;
    [ObservableProperty] private bool _showDestVolumeColumn = true;
    [ObservableProperty] private bool _showVolumeM3Column = true;
    [ObservableProperty] private bool _showMarginColumn = true;
    [ObservableProperty] private bool _showMarginPctColumn = true;
    [ObservableProperty] private bool _showRoundedColumn;
    [ObservableProperty] private bool _showTransportCostColumn = true;
    [ObservableProperty] private bool _showNetMarginColumn = true;
    [ObservableProperty] private bool _showNetMarginPctColumn = true;
    [ObservableProperty] private bool _showSourceMdsColumn;
    [ObservableProperty] private bool _showDestMdsColumn;

    // MDS daily consumption
    [ObservableProperty] private string? _mdsDailyConsumptionText;

    // Hauling route
    [ObservableProperty] private HaulingRoute? _selectedHaulingRoute;

    // Sort settings
    [ObservableProperty] private SortColumnOption _primarySortColumn;
    [ObservableProperty] private bool _primaryDescending = true;
    [ObservableProperty] private string? _primaryRoundingText;
    [ObservableProperty] private SortColumnOption _secondarySortColumn;
    [ObservableProperty] private bool _secondaryDescending;

    // Column presets (Phase 3A)
    [ObservableProperty] private string? _activePresetName;

    // Profit calculator (Phase 3D)
    [ObservableProperty] private bool _showProfitDrawer;
    private bool _profitDrawerDismissed;
    [ObservableProperty] private string? _profitItemName;
    [ObservableProperty] private string _profitUnitsText = "";
    [ObservableProperty] private string? _totalBuyCostText;
    [ObservableProperty] private string? _transportCostText;
    [ObservableProperty] private string? _transportRateLabel;
    [ObservableProperty] private string? _brokerFeeText;
    [ObservableProperty] private string? _salesTaxText;
    [ObservableProperty] private string? _totalCostText;
    [ObservableProperty] private string? _grossRevenueText;
    [ObservableProperty] private string? _netProfitText;
    [ObservableProperty] private string? _iskPerM3Text;
    [ObservableProperty] private string? _cargoSpaceText;
    [ObservableProperty] private string? _cargoWarningText;
    [ObservableProperty] private string? _sourceVolumeWarningText;
    [ObservableProperty] private string? _destVolumeWarningText;
    [ObservableProperty] private bool _isNetProfitPositive;
    [ObservableProperty] private double _netProfitValue;

    // Price detail for selected item
    [ObservableProperty] private string? _sourceMinSellText;
    [ObservableProperty] private string? _sourceMaxSellText;
    [ObservableProperty] private string? _sourceMinBuyText;
    [ObservableProperty] private string? _sourceMaxBuyText;
    [ObservableProperty] private string? _destMinSellText;
    [ObservableProperty] private string? _destMaxSellText;
    [ObservableProperty] private string? _destMinBuyText;
    [ObservableProperty] private string? _destMaxBuyText;

    // Active price indicators
    [ObservableProperty] private bool _isSourceMinSellActive;
    [ObservableProperty] private bool _isSourceMaxSellActive;
    [ObservableProperty] private bool _isSourceMinBuyActive;
    [ObservableProperty] private bool _isSourceMaxBuyActive;
    [ObservableProperty] private bool _isDestMinSellActive;
    [ObservableProperty] private bool _isDestMaxSellActive;
    [ObservableProperty] private bool _isDestMinBuyActive;
    [ObservableProperty] private bool _isDestMaxBuyActive;

    // Search history (Phase 3E)
    public ObservableCollection<string> RecentSearches { get; } = new();

    // Comparison history (Phase 3B)
    public ObservableCollection<ComparisonHistoryEntry> ComparisonHistory { get; } = new();

    public static List<SortColumnOption> SortableColumns { get; } =
    [
        new("(None)", null),
        new("Margin", "Margin"),
        new("Margin %", "MarginPercent"),
        new("Volume (m³)", "Volume"),
        new("Src Min Sell", "SourceMinSell"),
        new("Src Max Buy", "SourceMaxBuy"),
        new("Src Vol", "SourceSellVolume"),
        new("Dst Min Sell", "DestMinSell"),
        new("Dst Max Buy", "DestMaxBuy"),
        new("Dst Vol", "DestSellVolume"),
        new("Net Margin", "NetMargin"),
        new("Net Margin %", "NetMarginPercent"),
        new("Src MDS", "SourceMds"),
        new("Dst MDS", "DestMds"),
    ];

    public MarketFilterPanelViewModel FilterPanel { get; }

    public ObservableCollection<MarketComparisonRow> Results { get; } = new();

    public ObservableCollection<KnownStructure> Structures => _structureSettings.Structures;

    public ObservableCollection<HaulingRoute> HaulingRoutes => _haulingRateService?.Routes ?? new();

    // IStatusProvider
    public string StatusBarText => StatusText ?? "";
    public event Action? StatusBarTextChanged;

    // Column preset definitions
    public static readonly Dictionary<string, HashSet<string>> ColumnPresets = new()
    {
        ["Trader"] = ["Icon", "Item", "SourceSell", "DestSell", "Margin", "MarginPct", "DestVolume"],
        ["Hauler"] = ["Icon", "Item", "SourceSell", "DestSell", "VolumeM3", "TransportCost", "NetMargin", "NetMarginPct"],
        ["Full"] = ["Icon", "Category", "Item", "SourceSell", "SourceBuy", "SourceVolume", "DestSell", "DestBuy", "DestVolume", "VolumeM3", "Margin", "MarginPct", "TransportCost", "NetMargin", "NetMarginPct"],
        ["Minimal"] = ["Item", "SourceSell", "DestSell", "MarginPct"],
    };

    public MarketComparisonViewModel(
        StructureSettingsService structureSettings,
        UserPreferencesService preferencesService,
        StructureMarketRepository repository,
        HaulingRateService? haulingRateService = null,
        MarketSyncService? syncService = null,
        EsiClient? esi = null,
        ClipboardService? clipboardService = null,
        WatchlistService? watchlistService = null)
    {
        _structureSettings = structureSettings;
        _preferencesService = preferencesService;
        _repository = repository;
        _syncService = syncService;
        _haulingRateService = haulingRateService;
        _esi = esi;
        _clipboardService = clipboardService;
        _watchlistService = watchlistService;

        // Build filter fields
        _minSellPrice = new FilterField("Min", "e.g. 1000");
        _maxSellPrice = new FilterField("Max", "e.g. 1000000");
        _minSourceVolume = new FilterField("Min", "e.g. 100");
        _maxSourceVolume = new FilterField("Max", "e.g. 10000");
        _minDestVolume = new FilterField("Min", "e.g. 100");
        _maxDestVolume = new FilterField("Max", "e.g. 10000");
        _minMargin = new FilterField("Min (ISK)", "e.g. 1000000");
        _maxMargin = new FilterField("Max (ISK)", "e.g. 100000000");
        _minMarginPercent = new FilterField("Min %", "e.g. 5");
        _maxMarginPercent = new FilterField("Max %", "e.g. 50");
        _minVolume = new FilterField("Min", "e.g. 0.01");
        _maxVolume = new FilterField("Max", "e.g. 1000");
        _maxResults = new FilterField("Max", "500", 80, defaultValue: "500");

        // Organize into groups
        FilterPanel = new MarketFilterPanelViewModel();
        FilterPanel.Groups.Add(new FilterGroup("Sell Price", _minSellPrice, _maxSellPrice));
        FilterPanel.Groups.Add(new FilterGroup("Source Volume", _minSourceVolume, _maxSourceVolume));
        FilterPanel.Groups.Add(new FilterGroup("Dest Volume", _minDestVolume, _maxDestVolume));
        FilterPanel.Groups.Add(new FilterGroup("Margin", _minMargin, _maxMargin, _minMarginPercent, _maxMarginPercent));
        FilterPanel.Groups.Add(new FilterGroup("Volume (m³)", _minVolume, _maxVolume));
        FilterPanel.Groups.Add(new FilterGroup("Results", _maxResults));

        FilterPanel.Applied += OnFiltersApplied;
        FilterPanel.Cleared += OnFiltersCleared;

        // Load saved filter settings
        var filters = preferencesService.Preferences.ComparisonFilters;
        _minSellPrice.Text = filters.MinSellPrice?.ToString(CultureInfo.InvariantCulture);
        _maxSellPrice.Text = filters.MaxSellPrice?.ToString(CultureInfo.InvariantCulture);
        _minSourceVolume.Text = filters.MinSellVolume?.ToString(CultureInfo.InvariantCulture);
        _maxSourceVolume.Text = filters.MaxSellVolume?.ToString(CultureInfo.InvariantCulture);
        _minDestVolume.Text = filters.MinDestSellVolume?.ToString(CultureInfo.InvariantCulture);
        _maxDestVolume.Text = filters.MaxDestSellVolume?.ToString(CultureInfo.InvariantCulture);
        _minMargin.Text = filters.MinMargin?.ToString(CultureInfo.InvariantCulture);
        _maxMargin.Text = filters.MaxMargin?.ToString(CultureInfo.InvariantCulture);
        _minMarginPercent.Text = filters.MinMarginPercent?.ToString(CultureInfo.InvariantCulture);
        _maxMarginPercent.Text = filters.MaxMarginPercent?.ToString(CultureInfo.InvariantCulture);
        _minVolume.Text = filters.MinVolume?.ToString(CultureInfo.InvariantCulture);
        _maxVolume.Text = filters.MaxVolume?.ToString(CultureInfo.InvariantCulture);
        _maxResults.Text = filters.MaxResults.ToString(CultureInfo.InvariantCulture);

        // Load saved sort settings
        var sort = preferencesService.Preferences.ComparisonSort;
        _primarySortColumn = SortableColumns.FirstOrDefault(c => c.PropertyName == sort.PrimarySortProperty)
                             ?? SortableColumns.First(c => c.PropertyName == "MarginPercent");
        _primaryDescending = sort.PrimaryDescending;
        _primaryRoundingText = sort.PrimaryRounding?.ToString(CultureInfo.InvariantCulture);
        _secondarySortColumn = SortableColumns.FirstOrDefault(c => c.PropertyName == sort.SecondarySortProperty)
                               ?? SortableColumns.First(c => c.PropertyName is null);
        _secondaryDescending = sort.SecondaryDescending;

        // Load column visibility
        var prefs = preferencesService.Preferences;
        _showIconColumn = prefs.ShowCompIconColumn;
        _showCategoryColumn = prefs.ShowCompCategoryColumn;
        _showItemColumn = prefs.ShowCompItemColumn;
        _showSourceSellColumn = prefs.ShowCompSourceSellColumn;
        _showSourceBuyColumn = prefs.ShowCompSourceBuyColumn;
        _showSourceVolumeColumn = prefs.ShowCompSourceVolumeColumn;
        _showDestSellColumn = prefs.ShowCompDestSellColumn;
        _showDestBuyColumn = prefs.ShowCompDestBuyColumn;
        _showDestVolumeColumn = prefs.ShowCompDestVolumeColumn;
        _showVolumeM3Column = prefs.ShowCompVolumeM3Column;
        _showMarginColumn = prefs.ShowCompMarginColumn;
        _showMarginPctColumn = prefs.ShowCompMarginPctColumn;
        _showRoundedColumn = prefs.ShowCompRoundedColumn;
        _showTransportCostColumn = prefs.ShowCompTransportCostColumn;
        _showNetMarginColumn = prefs.ShowCompNetMarginColumn;
        _showNetMarginPctColumn = prefs.ShowCompNetMarginPctColumn;
        _showSourceMdsColumn = prefs.ShowCompSourceMdsColumn;
        _showDestMdsColumn = prefs.ShowCompDestMdsColumn;

        // Restore MDS daily consumption
        _mdsDailyConsumptionText = prefs.MdsDailyConsumption?.ToString();

        // Restore selected hauling route
        if (prefs.SelectedHaulingRouteId is not null && _haulingRateService is not null)
        {
            _selectedHaulingRoute = _haulingRateService.Routes
                .FirstOrDefault(r => r.Id == prefs.SelectedHaulingRouteId);
        }

        // Load active column preset
        _activePresetName = prefs.ActiveColumnPreset;

        // Load search history
        foreach (var term in prefs.RecentSearches)
            RecentSearches.Add(term);

        // Load comparison history
        foreach (var entry in prefs.ComparisonHistory)
            ComparisonHistory.Add(entry);

        // Restore last comparison pair (Phase 2F) — only from disk if PersistViewSelections
        var restored = false;
        if (prefs.PersistViewSelections && prefs.LastCompareSourceId.HasValue)
        {
            var src = Structures.FirstOrDefault(s => s.StructureId.Value == prefs.LastCompareSourceId.Value);
            if (src is not null)
            {
                _sourceStructure = src;
                restored = true;
            }
        }
        if (prefs.PersistViewSelections && prefs.LastCompareDestId.HasValue)
        {
            var dst = Structures.FirstOrDefault(s => s.StructureId.Value == prefs.LastCompareDestId.Value);
            if (dst is not null)
            {
                _destStructure = dst;
                restored = true;
            }
        }

        // Fallback to auto-select if no saved pair
        if (!restored)
        {
            if (Structures.Count >= 2)
            {
                _sourceStructure = Structures[0];
                _destStructure = Structures[1];
            }
            else if (Structures.Count == 1)
            {
                _sourceStructure = Structures[0];
            }
        }

        if (syncService is not null)
        {
            syncService.SyncCompleted += OnSyncCompleted;
        }
    }

    partial void OnSourceStructureChanged(KnownStructure? value) => UpdatePriceLabels();
    partial void OnDestStructureChanged(KnownStructure? value) => UpdatePriceLabels();

    private static string FormatPriceLabel(PriceCompareType type) => type switch
    {
        PriceCompareType.LowestSell  => "Lowest Sell",
        PriceCompareType.HighestSell => "Highest Sell",
        PriceCompareType.LowestBuy   => "Lowest Buy",
        PriceCompareType.HighestBuy  => "Highest Buy",
        _ => "Lowest Sell"
    };

    private void UpdatePriceLabels()
    {
        _sourcePriceType = SourceStructure?.SourceComparePrice ?? PriceCompareType.LowestSell;
        _destPriceType = DestStructure?.DestComparePrice ?? PriceCompareType.LowestSell;

        SourcePriceLabel = FormatPriceLabel(_sourcePriceType);
        DestPriceLabel = FormatPriceLabel(_destPriceType);

        IsSourceMinSellActive = _sourcePriceType == PriceCompareType.LowestSell;
        IsSourceMaxSellActive = _sourcePriceType == PriceCompareType.HighestSell;
        IsSourceMinBuyActive  = _sourcePriceType == PriceCompareType.LowestBuy;
        IsSourceMaxBuyActive  = _sourcePriceType == PriceCompareType.HighestBuy;

        IsDestMinSellActive = _destPriceType == PriceCompareType.LowestSell;
        IsDestMaxSellActive = _destPriceType == PriceCompareType.HighestSell;
        IsDestMinBuyActive  = _destPriceType == PriceCompareType.LowestBuy;
        IsDestMaxBuyActive  = _destPriceType == PriceCompareType.HighestBuy;
    }

    private void OnFiltersApplied()
    {
        SaveFilterSettings();
        if (SourceStructure is not null && DestStructure is not null)
        {
            CompareCommand.Execute(null);
        }
    }

    private void OnFiltersCleared()
    {
        // Reset sort to defaults
        PrimarySortColumn = SortableColumns.First(c => c.PropertyName == "MarginPercent");
        PrimaryDescending = true;
        PrimaryRoundingText = null;
        SecondarySortColumn = SortableColumns.First(c => c.PropertyName is null);
        SecondaryDescending = false;

        SaveFilterSettings();
        SaveSortSettings();
    }

    private void OnSyncCompleted()
    {
        if (SourceStructure is not null && DestStructure is not null)
        {
            CompareCommand.Execute(null);
        }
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
            if (!token.IsCancellationRequested)
                ResultsView?.Refresh();
        }
        catch (TaskCanceledException) { }
    }

    partial void OnStatusTextChanged(string? value)
    {
        StatusBarTextChanged?.Invoke();
    }

    partial void OnSelectedRowChanged(MarketComparisonRow? value)
    {
        if (value is not null)
        {
            ProfitItemName = value.TypeName;
            if (!_profitDrawerDismissed)
                ShowProfitDrawer = true;
            UpdatePriceDetail(value);
            RecalculateProfit();
        }
        else
        {
            ShowProfitDrawer = false;
        }
    }

    [RelayCommand]
    private void ToggleProfitDrawer()
    {
        if (ShowProfitDrawer)
        {
            ShowProfitDrawer = false;
            _profitDrawerDismissed = true;
        }
        else
        {
            ShowProfitDrawer = SelectedRow is not null;
            _profitDrawerDismissed = false;
        }
    }

    private static string FormatPrice(double? price) =>
        price.HasValue ? price.Value.ToString("N2") : "—";

    private void UpdatePriceDetail(MarketComparisonRow row)
    {
        SourceMinSellText = FormatPrice(row.SourceMinSell);
        SourceMaxSellText = FormatPrice(row.SourceMaxSell);
        SourceMinBuyText = FormatPrice(row.SourceMinBuy);
        SourceMaxBuyText = FormatPrice(row.SourceMaxBuy);
        DestMinSellText = FormatPrice(row.DestMinSell);
        DestMaxSellText = FormatPrice(row.DestMaxSell);
        DestMinBuyText = FormatPrice(row.DestMinBuy);
        DestMaxBuyText = FormatPrice(row.DestMaxBuy);
    }

    partial void OnProfitUnitsTextChanged(string value)
    {
        RecalculateProfit();
    }

    private void RecalculateProfit()
    {
        if (SelectedRow is null) return;

        if (!int.TryParse(ProfitUnitsText, out var units) || units <= 0)
        {
            TotalBuyCostText = "—";
            TransportCostText = "—";
            TransportRateLabel = null;
            BrokerFeeText = "—";
            SalesTaxText = "—";
            TotalCostText = "—";
            GrossRevenueText = "—";
            NetProfitText = "—";
            IskPerM3Text = "—";
            CargoSpaceText = "—";
            CargoWarningText = null;
            SourceVolumeWarningText = null;
            DestVolumeWarningText = null;
            IsNetProfitPositive = false;
            NetProfitValue = 0;
            return;
        }

        var row = SelectedRow;
        var brokerPct = _preferencesService.Preferences.DefaultBrokerFeePercent;
        var taxPct = _preferencesService.Preferences.DefaultSalesTaxPercent;

        var buyCost = TradingCalculationService.CalculateBuyCost(row.GetSourcePrice(_sourcePriceType) ?? 0, units);
        var grossRevenue = TradingCalculationService.CalculateGrossRevenue(row.GetDestPrice(_destPriceType) ?? 0, units);

        double transportCost = 0;
        TransportRateType? rateType = null;
        if (SelectedHaulingRoute is not null && row.Volume.HasValue)
        {
            var result = HaulingRoute.CalculateTotalTransportCost(SelectedHaulingRoute, row.Volume.Value, units);
            transportCost = result.Cost;
            rateType = result.RateType;
        }

        var brokerFee = TradingCalculationService.CalculateBrokerFee(grossRevenue, brokerPct);
        var salesTax = TradingCalculationService.CalculateSalesTax(grossRevenue, taxPct);
        var totalCost = buyCost + transportCost + brokerFee + salesTax;
        var netProfit = TradingCalculationService.CalculateNetProfit(grossRevenue, totalCost);
        var cargoM3 = (row.Volume ?? 0) * units;

        TotalBuyCostText = buyCost.ToString("N0");
        TransportCostText = transportCost.ToString("N0");
        TransportRateLabel = rateType switch
        {
            TransportRateType.Minimum => "minimum",
            TransportRateType.FullLoad => "full load",
            TransportRateType.PerM3 => "per m\u00b3",
            _ => null
        };
        BrokerFeeText = brokerFee.ToString("N0");
        SalesTaxText = salesTax.ToString("N0");
        TotalCostText = totalCost.ToString("N0");
        GrossRevenueText = grossRevenue.ToString("N0");
        NetProfitText = netProfit.ToString("N0");
        NetProfitValue = netProfit;
        IsNetProfitPositive = netProfit >= 0;
        CargoSpaceText = $"{cargoM3:N0} m³";

        // Warn if cargo exceeds full load capacity
        if (SelectedHaulingRoute?.FullLoadCapacityM3 is > 0 && row.Volume is > 0
            && cargoM3 > SelectedHaulingRoute.FullLoadCapacityM3.Value)
        {
            var maxUnits = TradingCalculationService.CalculateMaxUnitsPerLoad(SelectedHaulingRoute.FullLoadCapacityM3.Value, row.Volume.Value);
            CargoWarningText = $"Exceeds max capacity ({SelectedHaulingRoute.FullLoadCapacityM3.Value:N0} m\u00b3). Max per load: {maxUnits:N0} units";
        }
        else
        {
            CargoWarningText = null;
        }

        // Warn if units exceed available source/dest volume (check appropriate volume for price type)
        var sourceAvailVol = row.GetSourceVolume(_sourcePriceType);
        SourceVolumeWarningText = units > sourceAvailVol
            ? $"Source only has {sourceAvailVol:N0} units available"
            : null;

        var destAvailVol = row.GetDestVolume(_destPriceType);
        DestVolumeWarningText = units > destAvailVol
            ? $"Dest only has {destAvailVol:N0} units listed"
            : null;

        if (cargoM3 > 0)
        {
            var iskPerM3 = TradingCalculationService.CalculateIskPerM3(netProfit, cargoM3);
            IskPerM3Text = $"{iskPerM3:N0} ISK/m³";
        }
        else
        {
            IskPerM3Text = "—";
        }
    }

    partial void OnShowIconColumnChanged(bool value) => SaveColumnPreferences();
    partial void OnShowCategoryColumnChanged(bool value) => SaveColumnPreferences();
    partial void OnShowItemColumnChanged(bool value) => SaveColumnPreferences();
    partial void OnShowSourceSellColumnChanged(bool value) => SaveColumnPreferences();
    partial void OnShowSourceBuyColumnChanged(bool value) => SaveColumnPreferences();
    partial void OnShowSourceVolumeColumnChanged(bool value) => SaveColumnPreferences();
    partial void OnShowDestSellColumnChanged(bool value) => SaveColumnPreferences();
    partial void OnShowDestBuyColumnChanged(bool value) => SaveColumnPreferences();
    partial void OnShowDestVolumeColumnChanged(bool value) => SaveColumnPreferences();
    partial void OnShowVolumeM3ColumnChanged(bool value) => SaveColumnPreferences();
    partial void OnShowMarginColumnChanged(bool value) => SaveColumnPreferences();
    partial void OnShowMarginPctColumnChanged(bool value) => SaveColumnPreferences();
    partial void OnShowRoundedColumnChanged(bool value) => SaveColumnPreferences();
    partial void OnShowTransportCostColumnChanged(bool value) => SaveColumnPreferences();
    partial void OnShowNetMarginColumnChanged(bool value) => SaveColumnPreferences();
    partial void OnShowNetMarginPctColumnChanged(bool value) => SaveColumnPreferences();
    partial void OnShowSourceMdsColumnChanged(bool value) => SaveColumnPreferences();
    partial void OnShowDestMdsColumnChanged(bool value) => SaveColumnPreferences();

    partial void OnMdsDailyConsumptionTextChanged(string? value)
    {
        var parsed = int.TryParse(value, out var v) && v > 0 ? (int?)v : null;
        _preferencesService.Preferences.MdsDailyConsumption = parsed;
        _preferencesService.Save();
        ApplyMds();
    }

    partial void OnSelectedHaulingRouteChanged(HaulingRoute? value)
    {
        _preferencesService.Preferences.SelectedHaulingRouteId = value?.Id;
        _preferencesService.Save();
        ApplyHaulingCosts();
    }

    private void ApplyHaulingCosts()
    {
        foreach (var row in Results)
        {
            if (SelectedHaulingRoute is not null && row.Volume.HasValue)
            {
                var transportCost = HaulingRoute.CalculatePerUnitCost(SelectedHaulingRoute, row.Volume.Value);
                row.TransportCost = transportCost;
                row.NetMargin = TradingCalculationService.CalculateNetMargin(row.Margin, transportCost);
                var srcPrice = row.GetSourcePrice(_sourcePriceType);
                row.NetMarginPercent = TradingCalculationService.CalculateNetMarginPercent(row.NetMargin, srcPrice);
            }
            else
            {
                row.TransportCost = null;
                row.NetMargin = null;
                row.NetMarginPercent = null;
            }
        }

        ResultsView?.Refresh();
    }

    private void ApplyMds()
    {
        var daily = int.TryParse(MdsDailyConsumptionText, out var v) && v > 0 ? (int?)v : null;

        foreach (var row in Results)
        {
            if (daily.HasValue)
            {
                row.SourceMds = TradingCalculationService.CalculateMds(row.SourceSellVolume, daily.Value);
                row.DestMds = TradingCalculationService.CalculateMds(row.DestSellVolume, daily.Value);
            }
            else
            {
                row.SourceMds = null;
                row.DestMds = null;
            }
        }

        ResultsView?.Refresh();
    }

    private void SaveColumnPreferences()
    {
        var prefs = _preferencesService.Preferences;
        prefs.ShowCompIconColumn = ShowIconColumn;
        prefs.ShowCompCategoryColumn = ShowCategoryColumn;
        prefs.ShowCompItemColumn = ShowItemColumn;
        prefs.ShowCompSourceSellColumn = ShowSourceSellColumn;
        prefs.ShowCompSourceBuyColumn = ShowSourceBuyColumn;
        prefs.ShowCompSourceVolumeColumn = ShowSourceVolumeColumn;
        prefs.ShowCompDestSellColumn = ShowDestSellColumn;
        prefs.ShowCompDestBuyColumn = ShowDestBuyColumn;
        prefs.ShowCompDestVolumeColumn = ShowDestVolumeColumn;
        prefs.ShowCompVolumeM3Column = ShowVolumeM3Column;
        prefs.ShowCompMarginColumn = ShowMarginColumn;
        prefs.ShowCompMarginPctColumn = ShowMarginPctColumn;
        prefs.ShowCompRoundedColumn = ShowRoundedColumn;
        prefs.ShowCompTransportCostColumn = ShowTransportCostColumn;
        prefs.ShowCompNetMarginColumn = ShowNetMarginColumn;
        prefs.ShowCompNetMarginPctColumn = ShowNetMarginPctColumn;
        prefs.ShowCompSourceMdsColumn = ShowSourceMdsColumn;
        prefs.ShowCompDestMdsColumn = ShowDestMdsColumn;
        _preferencesService.Save();
    }

    [RelayCommand]
    private void ApplyColumnPreset(string presetName)
    {
        if (!ColumnPresets.TryGetValue(presetName, out var preset)) return;

        ShowIconColumn = preset.Contains("Icon");
        ShowCategoryColumn = preset.Contains("Category");
        ShowItemColumn = preset.Contains("Item");
        ShowSourceSellColumn = preset.Contains("SourceSell");
        ShowSourceBuyColumn = preset.Contains("SourceBuy");
        ShowSourceVolumeColumn = preset.Contains("SourceVolume");
        ShowDestSellColumn = preset.Contains("DestSell");
        ShowDestBuyColumn = preset.Contains("DestBuy");
        ShowDestVolumeColumn = preset.Contains("DestVolume");
        ShowVolumeM3Column = preset.Contains("VolumeM3");
        ShowMarginColumn = preset.Contains("Margin");
        ShowMarginPctColumn = preset.Contains("MarginPct");
        ShowRoundedColumn = preset.Contains("Rounded");
        ShowTransportCostColumn = preset.Contains("TransportCost");
        ShowNetMarginColumn = preset.Contains("NetMargin");
        ShowNetMarginPctColumn = preset.Contains("NetMarginPct");
        ShowSourceMdsColumn = preset.Contains("SourceMds");
        ShowDestMdsColumn = preset.Contains("DestMds");

        ActivePresetName = presetName;
        _preferencesService.Preferences.ActiveColumnPreset = presetName;
        _preferencesService.Save();
    }

    [RelayCommand]
    private void SwapStructures()
    {
        (SourceStructure, DestStructure) = (DestStructure, SourceStructure);
    }

    [RelayCommand]
    private void ApplySort()
    {
        if (Results.Count == 0) return;

        var comparer = BuildComparer();
        foreach (var row in Results)
            row.RoundedSortValue = comparer.GetRoundedPrimaryValue(row);

        var view = new DataGridCollectionView(Results);
        AddSortDescriptions(view);
        view.Filter = FilterRow;
        ResultsView = view;

        SaveSortSettings();
    }

    [RelayCommand]
    private async Task Compare()
    {
        if (SourceStructure is null || DestStructure is null)
        {
            ErrorMessage = "Select both source and destination structures.";
            return;
        }

        try
        {
            IsLoading = true;
            ErrorMessage = null;
            ResultsView = null;
            Results.Clear();

            SaveFilterSettings();
            SaveSortSettings();

            // Save comparison pair — always update in-memory for session persistence,
            // only write to disk if PersistViewSelections is enabled
            _preferencesService.Preferences.LastCompareSourceId = SourceStructure.StructureId.Value;
            _preferencesService.Preferences.LastCompareDestId = DestStructure.StructureId.Value;
            if (_preferencesService.Preferences.PersistViewSelections)
                _preferencesService.Save();

            // Resolve price types from per-structure settings
            UpdatePriceLabels();

            var filters = _preferencesService.Preferences.ComparisonFilters;
            var excluded = _preferencesService.Preferences.ExcludedTypeIds;

            var dtos = await _repository.CompareStructuresAsync(
                SourceStructure.StructureId.Value,
                DestStructure.StructureId.Value,
                sourceCol: KnownStructure.ToPriceColumn(_sourcePriceType, "s"),
                destCol: KnownStructure.ToPriceColumn(_destPriceType, "d"),
                minSellPrice: filters.MinSellPrice,
                maxSellPrice: filters.MaxSellPrice,
                minSellVolume: filters.MinSellVolume,
                maxSellVolume: filters.MaxSellVolume,
                minDestSellVolume: filters.MinDestSellVolume,
                maxDestSellVolume: filters.MaxDestSellVolume,
                minMargin: filters.MinMargin,
                maxMargin: filters.MaxMargin,
                minMarginPercent: filters.MinMarginPercent,
                maxMarginPercent: filters.MaxMarginPercent,
                minVolume: filters.MinVolume,
                maxVolume: filters.MaxVolume,
                excludedTypeIds: excluded.Count > 0 ? excluded : null,
                maxResults: filters.MaxResults);

            var rows = dtos.Select(dto => new MarketComparisonRow(dto)).ToList();

            var comparer = BuildComparer();
            foreach (var row in rows)
            {
                row.RoundedSortValue = comparer.GetRoundedPrimaryValue(row);
                Results.Add(row);
            }

            // Apply hauling costs before creating the view
            if (SelectedHaulingRoute is not null)
            {
                foreach (var row in rows)
                {
                    if (row.Volume.HasValue)
                    {
                        var transportCost = HaulingRoute.CalculatePerUnitCost(SelectedHaulingRoute, row.Volume.Value);
                        row.TransportCost = transportCost;
                        row.NetMargin = TradingCalculationService.CalculateNetMargin(row.Margin, transportCost);
                        var srcPrice = row.GetSourcePrice(_sourcePriceType);
                        row.NetMarginPercent = TradingCalculationService.CalculateNetMarginPercent(row.NetMargin, srcPrice);
                    }
                }
            }

            // Apply MDS
            if (int.TryParse(MdsDailyConsumptionText, out var daily) && daily > 0)
            {
                foreach (var row in rows)
                {
                    row.SourceMds = TradingCalculationService.CalculateMds(row.SourceSellVolume, daily);
                    row.DestMds = TradingCalculationService.CalculateMds(row.DestSellVolume, daily);
                }
            }

            var view = new DataGridCollectionView(Results);
            AddSortDescriptions(view);
            view.Filter = FilterRow;
            ResultsView = view;

            StatusText = $"{Results.Count} items found — {DateTime.Now:HH:mm:ss}";

            // Save search term
            SaveSearchTerm(SearchText);

            // Save to comparison history (Phase 3B)
            SaveComparisonHistory(rows);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Comparison failed: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void SaveComparisonHistory(List<MarketComparisonRow> rows)
    {
        if (SourceStructure is null || DestStructure is null) return;

        var topItem = rows.OrderByDescending(r => r.MarginPercent ?? 0).FirstOrDefault();
        var entry = new ComparisonHistoryEntry
        {
            SourceId = SourceStructure.StructureId.Value,
            SourceName = SourceStructure.Name,
            DestId = DestStructure.StructureId.Value,
            DestName = DestStructure.Name,
            Timestamp = DateTime.UtcNow.ToString("o"),
            ResultCount = rows.Count,
            TopMarginItem = topItem?.TypeName
        };

        ComparisonHistory.Insert(0, entry);
        while (ComparisonHistory.Count > 10)
            ComparisonHistory.RemoveAt(ComparisonHistory.Count - 1);

        _preferencesService.Preferences.ComparisonHistory = ComparisonHistory.ToList();
        _preferencesService.Save();
    }

    [RelayCommand]
    private void LoadHistoryEntry(ComparisonHistoryEntry? entry)
    {
        if (entry is null) return;

        var src = Structures.FirstOrDefault(s => s.StructureId.Value == entry.SourceId);
        var dst = Structures.FirstOrDefault(s => s.StructureId.Value == entry.DestId);

        if (src is not null) SourceStructure = src;
        if (dst is not null) DestStructure = dst;

        CompareCommand.Execute(null);
    }

    private void SaveSearchTerm(string? term)
    {
        if (string.IsNullOrWhiteSpace(term)) return;

        var trimmed = term.Trim();
        RecentSearches.Remove(trimmed);
        RecentSearches.Insert(0, trimmed);
        while (RecentSearches.Count > 20)
            RecentSearches.RemoveAt(RecentSearches.Count - 1);

        _preferencesService.Preferences.RecentSearches = RecentSearches.ToList();
        _preferencesService.Save();
    }

    private RoundedMarketComparer BuildComparer()
    {
        return new RoundedMarketComparer(
            PrimarySortColumn.PropertyName,
            PrimaryDescending,
            TryParseDouble(PrimaryRoundingText),
            SecondarySortColumn.PropertyName,
            SecondaryDescending);
    }

    private void AddSortDescriptions(DataGridCollectionView view)
    {
        if (PrimarySortColumn.PropertyName is not null)
        {
            var dir = PrimaryDescending ? ListSortDirection.Descending : ListSortDirection.Ascending;
            var rounding = TryParseDouble(PrimaryRoundingText);
            view.SortDescriptions.Add(DataGridSortDescription.FromPath(
                PrimarySortColumn.PropertyName, dir, new PropertyValueComparer(rounding)));
        }

        if (SecondarySortColumn.PropertyName is not null)
        {
            var dir = SecondaryDescending ? ListSortDirection.Descending : ListSortDirection.Ascending;
            view.SortDescriptions.Add(DataGridSortDescription.FromPath(
                SecondarySortColumn.PropertyName, dir, new PropertyValueComparer()));
        }
    }

    private sealed class PropertyValueComparer : IComparer
    {
        private readonly double? _rounding;

        public PropertyValueComparer(double? rounding = null) => _rounding = rounding;

        public int Compare(object? x, object? y)
        {
            var a = Round(ToDouble(x));
            var b = Round(ToDouble(y));
            if (a is null && b is null) return 0;
            if (a is null) return 1;
            if (b is null) return -1;
            return a.Value.CompareTo(b.Value);
        }

        private double? Round(double? value) =>
            value.HasValue && _rounding is > 0
                ? Math.Floor(value.Value / _rounding.Value) * _rounding.Value
                : value;

        private static double? ToDouble(object? obj) => obj switch
        {
            double d => d,
            long l => l,
            int i => i,
            _ => null
        };
    }

    private void SaveSortSettings()
    {
        var sort = _preferencesService.Preferences.ComparisonSort;
        sort.PrimarySortProperty = PrimarySortColumn.PropertyName;
        sort.PrimaryDescending = PrimaryDescending;
        sort.PrimaryRounding = TryParseDouble(PrimaryRoundingText);
        sort.SecondarySortProperty = SecondarySortColumn.PropertyName;
        sort.SecondaryDescending = SecondaryDescending;
        _preferencesService.Save();
    }

    private void SaveFilterSettings()
    {
        var filters = _preferencesService.Preferences.ComparisonFilters;
        filters.MinSellPrice = _minSellPrice.AsDouble();
        filters.MaxSellPrice = _maxSellPrice.AsDouble();
        filters.MinSellVolume = _minSourceVolume.AsLong();
        filters.MaxSellVolume = _maxSourceVolume.AsLong();
        filters.MinDestSellVolume = _minDestVolume.AsLong();
        filters.MaxDestSellVolume = _maxDestVolume.AsLong();
        filters.MinMargin = _minMargin.AsDouble();
        filters.MaxMargin = _maxMargin.AsDouble();
        filters.MinMarginPercent = _minMarginPercent.AsDouble();
        filters.MaxMarginPercent = _maxMarginPercent.AsDouble();
        filters.MinVolume = _minVolume.AsDouble();
        filters.MaxVolume = _maxVolume.AsDouble();
        filters.MaxResults = _maxResults.AsInt() ?? 500;
        _preferencesService.Save();
    }

    private bool FilterRow(object obj)
    {
        if (string.IsNullOrWhiteSpace(SearchText))
            return true;

        if (obj is not MarketComparisonRow row)
            return false;

        var tokens = SearchText.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        foreach (var token in tokens)
        {
            if (!SearchHelpers.FuzzyMatch(row.TypeName, token) &&
                !SearchHelpers.FuzzyMatch(row.Category, token))
            {
                return false;
            }
        }

        return true;
    }

    // Context menu commands

    [RelayCommand]
    private async Task CopyRow(MarketComparisonRow? row)
    {
        if (row is null || _clipboardService is null) return;
        await _clipboardService.CopyRowAsync(KeyBindingHelper.FormatComparisonRow(row));
    }

    [RelayCommand]
    private async Task CopyAllResults()
    {
        if (_clipboardService is null) return;
        await _clipboardService.CopyGridAsync(Results.Select(KeyBindingHelper.FormatComparisonRow));
    }

    [RelayCommand]
    private async Task OpenMarketInGame(MarketComparisonRow? row)
    {
        if (row is null || _esi is null) return;
        await _esi.Ui.OpenMarketDetailsAsync((int)row.TypeId);
    }

    [RelayCommand]
    private void ExcludeItem(MarketComparisonRow? row)
    {
        if (row is null) return;

        if (!_preferencesService.Preferences.ExcludedTypeIds.Contains(row.TypeId))
        {
            _preferencesService.Preferences.ExcludedTypeIds.Add(row.TypeId);
            _preferencesService.Save();

            Results.Remove(row);
            ResultsView?.Refresh();
        }
    }

    [RelayCommand]
    private void AddToWatchlist(MarketComparisonRow? row)
    {
        if (row is null || _watchlistService is null) return;
        _watchlistService.Add(row.TypeId, row.TypeName);
    }

    [RelayCommand]
    private void RemoveFromWatchlist(MarketComparisonRow? row)
    {
        if (row is null || _watchlistService is null) return;
        _watchlistService.Remove(row.TypeId);
    }

    [RelayCommand]
    private async Task CopyProfitSummary()
    {
        if (_clipboardService is null || SelectedRow is null) return;

        var sb = new StringBuilder();
        sb.AppendLine($"**{ProfitItemName}** — {ProfitUnitsText} units");
        sb.AppendLine($"Gross Revenue: {GrossRevenueText} ISK");
        sb.AppendLine($"Buy Cost: {TotalBuyCostText} ISK");
        sb.AppendLine($"Transport: {TransportCostText} ISK");
        sb.AppendLine($"Broker Fee: {BrokerFeeText} ISK");
        sb.AppendLine($"Sales Tax: {SalesTaxText} ISK");
        sb.AppendLine($"Total Cost: {TotalCostText} ISK");
        sb.AppendLine($"**Net Profit: {NetProfitText} ISK**");
        sb.AppendLine($"Cargo: {CargoSpaceText}");

        await _clipboardService.CopyCellAsync(sb.ToString());
    }

    [RelayCommand]
    private void ClearSearch()
    {
        SearchText = null;
    }

    private static double? TryParseDouble(string? text)
        => double.TryParse(text, CultureInfo.InvariantCulture, out var v) ? v : null;
}
