using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Collections;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EveOnline.Industry.Helpers;
using EveOnline.Industry.Infrastructure.Local.Persistance;
using EveOnline.Industry.Services;

namespace EveOnline.Industry.ViewModels;

public record SortColumnOption(string DisplayName, string? PropertyName)
{
    public override string ToString() => DisplayName;
}

public partial class MarketComparisonViewModel : ViewModelBase
{
    private readonly StructureSettingsService _structureSettings;
    private readonly UserPreferencesService _preferencesService;
    private readonly StructureMarketRepository _repository;
    private readonly MarketSyncService? _syncService;
    private readonly HaulingRateService? _haulingRateService;

    private CancellationTokenSource? _searchCts;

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

    // Hauling route
    [ObservableProperty] private HaulingRoute? _selectedHaulingRoute;

    // Sort settings
    [ObservableProperty] private SortColumnOption _primarySortColumn;
    [ObservableProperty] private bool _primaryDescending = true;
    [ObservableProperty] private string? _primaryRoundingText;
    [ObservableProperty] private SortColumnOption _secondarySortColumn;
    [ObservableProperty] private bool _secondaryDescending;

    public static List<SortColumnOption> SortableColumns { get; } =
    [
        new("(None)", null),
        new("Margin", "Margin"),
        new("Margin %", "MarginPercent"),
        new("Volume (m³)", "Volume"),
        new("Src Sell", "SourceBestSell"),
        new("Src Buy", "SourceBestBuy"),
        new("Src Vol", "SourceSellVolume"),
        new("Dst Sell", "DestBestSell"),
        new("Dst Buy", "DestBestBuy"),
        new("Dst Vol", "DestSellVolume"),
        new("Net Margin", "NetMargin"),
        new("Net Margin %", "NetMarginPercent"),
    ];

    public MarketFilterPanelViewModel FilterPanel { get; }

    public ObservableCollection<MarketComparisonRow> Results { get; } = new();

    public ObservableCollection<KnownStructure> Structures => _structureSettings.Structures;

    public ObservableCollection<HaulingRoute> HaulingRoutes => _haulingRateService?.Routes ?? new();

    public MarketComparisonViewModel(
        StructureSettingsService structureSettings,
        UserPreferencesService preferencesService,
        StructureMarketRepository repository,
        HaulingRateService? haulingRateService = null,
        MarketSyncService? syncService = null)
    {
        _structureSettings = structureSettings;
        _preferencesService = preferencesService;
        _repository = repository;
        _syncService = syncService;
        _haulingRateService = haulingRateService;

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

        // Restore selected hauling route
        if (prefs.SelectedHaulingRouteId is not null && _haulingRateService is not null)
        {
            _selectedHaulingRoute = _haulingRateService.Routes
                .FirstOrDefault(r => r.Id == prefs.SelectedHaulingRouteId);
        }

        // Auto-select first two structures
        if (Structures.Count >= 2)
        {
            _sourceStructure = Structures[0];
            _destStructure = Structures[1];
        }
        else if (Structures.Count == 1)
        {
            _sourceStructure = Structures[0];
        }

        if (syncService is not null)
        {
            syncService.SyncCompleted += OnSyncCompleted;
        }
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
                var transportCost = HaulingRateService.CalculatePerUnitCost(SelectedHaulingRoute, row.Volume.Value);
                row.TransportCost = transportCost;
                row.NetMargin = row.Margin.HasValue ? row.Margin.Value - transportCost : null;
                row.NetMarginPercent = row.NetMargin.HasValue && row.SourceBestSell is > 0
                    ? row.NetMargin.Value / row.SourceBestSell.Value * 100.0
                    : null;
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

            var filters = _preferencesService.Preferences.ComparisonFilters;
            var excluded = _preferencesService.Preferences.ExcludedTypeIds;

            var dtos = await _repository.CompareStructuresAsync(
                SourceStructure.StructureId.Value,
                DestStructure.StructureId.Value,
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
                        var transportCost = HaulingRateService.CalculatePerUnitCost(SelectedHaulingRoute, row.Volume.Value);
                        row.TransportCost = transportCost;
                        row.NetMargin = row.Margin.HasValue ? row.Margin.Value - transportCost : null;
                        row.NetMarginPercent = row.NetMargin.HasValue && row.SourceBestSell is > 0
                            ? row.NetMargin.Value / row.SourceBestSell.Value * 100.0
                            : null;
                    }
                }
            }

            var view = new DataGridCollectionView(Results);
            AddSortDescriptions(view);
            view.Filter = FilterRow;
            ResultsView = view;

            StatusText = $"{Results.Count} items found — {DateTime.Now:HH:mm:ss}";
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

    private static double? TryParseDouble(string? text)
        => double.TryParse(text, CultureInfo.InvariantCulture, out var v) ? v : null;
}
