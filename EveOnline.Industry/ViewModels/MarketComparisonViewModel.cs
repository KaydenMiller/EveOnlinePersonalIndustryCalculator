using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Collections;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EveOnline.Industry.Infrastructure.Local.Persistance;
using EveOnline.Industry.Services;

namespace EveOnline.Industry.ViewModels;

public partial class MarketComparisonViewModel : ViewModelBase
{
    private readonly StructureSettingsService _structureSettings;
    private readonly UserPreferencesService _preferencesService;
    private readonly StructureMarketRepository _repository;
    private readonly MarketSyncService? _syncService;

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

    // Filter fields — string for TextBox binding, parsed to numbers when querying
    [ObservableProperty] private string? _minSellPriceText;
    [ObservableProperty] private string? _maxSellPriceText;
    [ObservableProperty] private string? _minSellVolumeText;
    [ObservableProperty] private string? _maxSellVolumeText;
    [ObservableProperty] private string? _minMarginText;
    [ObservableProperty] private string? _maxMarginText;
    [ObservableProperty] private string? _minMarginPercentText;
    [ObservableProperty] private string? _maxMarginPercentText;
    [ObservableProperty] private string? _minVolumeText;
    [ObservableProperty] private string? _maxVolumeText;
    [ObservableProperty] private string? _maxResultsText;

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

    public ObservableCollection<MarketComparisonRow> Results { get; } = new();

    public ObservableCollection<KnownStructure> Structures => _structureSettings.Structures;

    public MarketComparisonViewModel(
        StructureSettingsService structureSettings,
        UserPreferencesService preferencesService,
        StructureMarketRepository repository,
        MarketSyncService? syncService = null)
    {
        _structureSettings = structureSettings;
        _preferencesService = preferencesService;
        _repository = repository;
        _syncService = syncService;

        // Load saved filter settings
        var filters = preferencesService.Preferences.ComparisonFilters;
        _minSellPriceText = filters.MinSellPrice?.ToString(CultureInfo.InvariantCulture);
        _maxSellPriceText = filters.MaxSellPrice?.ToString(CultureInfo.InvariantCulture);
        _minSellVolumeText = filters.MinSellVolume?.ToString(CultureInfo.InvariantCulture);
        _maxSellVolumeText = filters.MaxSellVolume?.ToString(CultureInfo.InvariantCulture);
        _minMarginText = filters.MinMargin?.ToString(CultureInfo.InvariantCulture);
        _maxMarginText = filters.MaxMargin?.ToString(CultureInfo.InvariantCulture);
        _minMarginPercentText = filters.MinMarginPercent?.ToString(CultureInfo.InvariantCulture);
        _maxMarginPercentText = filters.MaxMarginPercent?.ToString(CultureInfo.InvariantCulture);
        _minVolumeText = filters.MinVolume?.ToString(CultureInfo.InvariantCulture);
        _maxVolumeText = filters.MaxVolume?.ToString(CultureInfo.InvariantCulture);
        _maxResultsText = filters.MaxResults.ToString(CultureInfo.InvariantCulture);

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

    private void OnSyncCompleted()
    {
        if (SourceStructure is not null && DestStructure is not null)
        {
            CompareCommand.Execute(null);
        }
    }

    partial void OnSearchTextChanged(string? value)
    {
        ResultsView?.Refresh();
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
        _preferencesService.Save();
    }

    [RelayCommand]
    private void SwapStructures()
    {
        (SourceStructure, DestStructure) = (DestStructure, SourceStructure);
    }

    [RelayCommand]
    private void ClearFilters()
    {
        MinSellPriceText = null;
        MaxSellPriceText = null;
        MinSellVolumeText = null;
        MaxSellVolumeText = null;
        MinMarginText = null;
        MaxMarginText = null;
        MinMarginPercentText = null;
        MaxMarginPercentText = null;
        MinVolumeText = null;
        MaxVolumeText = null;
        MaxResultsText = "500";
        SaveFilterSettings();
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

            var filters = _preferencesService.Preferences.ComparisonFilters;
            var excluded = _preferencesService.Preferences.ExcludedTypeIds;

            var dtos = await _repository.CompareStructuresAsync(
                SourceStructure.StructureId.Value,
                DestStructure.StructureId.Value,
                minSellPrice: filters.MinSellPrice,
                maxSellPrice: filters.MaxSellPrice,
                minSellVolume: filters.MinSellVolume,
                maxSellVolume: filters.MaxSellVolume,
                minMargin: filters.MinMargin,
                maxMargin: filters.MaxMargin,
                minMarginPercent: filters.MinMarginPercent,
                maxMarginPercent: filters.MaxMarginPercent,
                minVolume: filters.MinVolume,
                maxVolume: filters.MaxVolume,
                excludedTypeIds: excluded.Count > 0 ? excluded : null,
                maxResults: filters.MaxResults);

            foreach (var dto in dtos)
            {
                Results.Add(new MarketComparisonRow(dto));
            }

            var view = new DataGridCollectionView(Results);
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

    private void SaveFilterSettings()
    {
        var filters = _preferencesService.Preferences.ComparisonFilters;
        filters.MinSellPrice = TryParseDouble(MinSellPriceText);
        filters.MaxSellPrice = TryParseDouble(MaxSellPriceText);
        filters.MinSellVolume = TryParseLong(MinSellVolumeText);
        filters.MaxSellVolume = TryParseLong(MaxSellVolumeText);
        filters.MinMargin = TryParseDouble(MinMarginText);
        filters.MaxMargin = TryParseDouble(MaxMarginText);
        filters.MinMarginPercent = TryParseDouble(MinMarginPercentText);
        filters.MaxMarginPercent = TryParseDouble(MaxMarginPercentText);
        filters.MinVolume = TryParseDouble(MinVolumeText);
        filters.MaxVolume = TryParseDouble(MaxVolumeText);
        filters.MaxResults = TryParseInt(MaxResultsText) ?? 500;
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
            if (!FuzzyMatch(row.TypeName, token) &&
                !FuzzyMatch(row.Category, token))
            {
                return false;
            }
        }

        return true;
    }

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

    private static double? TryParseDouble(string? text)
        => double.TryParse(text, CultureInfo.InvariantCulture, out var v) ? v : null;

    private static long? TryParseLong(string? text)
        => long.TryParse(text, CultureInfo.InvariantCulture, out var v) ? v : null;

    private static int? TryParseInt(string? text)
        => int.TryParse(text, CultureInfo.InvariantCulture, out var v) ? v : null;
}
