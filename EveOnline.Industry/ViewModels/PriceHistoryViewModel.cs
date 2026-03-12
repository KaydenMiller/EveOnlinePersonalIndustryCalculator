using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EveOnline.Core.Ids;
using EveOnline.Esi.Client;
using EveOnline.Industry.Domain.Aggregates.MarketHistory;
using EveOnline.Industry.Helpers;
using EveOnline.Industry.Infrastructure.Local.Persistance;
using EveOnline.Industry.Services;
using EveOnline.Industry.StaticData.Infrastructure;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using Microsoft.EntityFrameworkCore;
using SkiaSharp;

namespace EveOnline.Industry.ViewModels;

public partial class PriceHistoryViewModel : ViewModelBase, IStatusProvider
{
    private readonly StructureSettingsService _structureSettings;
    private readonly MarketHistoryRepository _marketHistoryRepository;
    private readonly StructureMarketRepository? _marketRepository;
    private readonly UserPreferencesService? _preferencesService;
    private readonly EsiClient? _esi;
    private readonly EveOnlineDbContext? _sdeDb;

    // --- Market browser ---

    [ObservableProperty]
    private string _searchText = "";

    [ObservableProperty]
    private string _statusBarText = "Ready";

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private bool _showBrowser = true;

    [ObservableProperty]
    private IReadOnlyList<MarketCategoryNode> _categoryNodes = [];

    [ObservableProperty]
    private MarketCategoryNode? _selectedNode;

    [ObservableProperty]
    private bool _hasItems;

    // --- Chart state ---

    [ObservableProperty]
    private string? _selectedItemName;

    [ObservableProperty]
    private string? _selectedItemIconUrl;

    [ObservableProperty]
    private int _selectedDays = 90;

    [ObservableProperty]
    private ISeries[] _candlestickSeries = [];

    [ObservableProperty]
    private ISeries[] _volumeSeries = [];

    [ObservableProperty]
    private Axis[] _priceXAxes = [];

    [ObservableProperty]
    private Axis[] _priceYAxes = [];

    [ObservableProperty]
    private Axis[] _volumeXAxes = [];

    [ObservableProperty]
    private Axis[] _volumeYAxes = [];

    [ObservableProperty]
    private string _priceStatsText = "";

    [ObservableProperty]
    private string _volumeStatsText = "";

    [ObservableProperty]
    private KnownStructure? _selectedStructure;

    public string BrowserToggleText => ShowBrowser ? "Hide Browser" : "Show Browser";

    public ObservableCollection<KnownStructure> Structures => _structureSettings.Structures;

    public List<int> DayOptions { get; } = [30, 60, 90, 180, 365];

    public event Action? StatusBarTextChanged;

    private CancellationTokenSource? _searchCts;
    private long _currentTypeId;
    private long _currentRegionId;
    private List<MarketItemSummaryRow> _allItems = [];

    public PriceHistoryViewModel(
        StructureSettingsService structureSettings,
        MarketHistoryRepository marketHistoryRepository,
        StructureMarketRepository? marketRepository = null,
        UserPreferencesService? preferencesService = null,
        EsiClient? esi = null,
        EveOnlineDbContext? sdeDb = null)
    {
        _structureSettings = structureSettings;
        _marketHistoryRepository = marketHistoryRepository;
        _marketRepository = marketRepository;
        _preferencesService = preferencesService;
        _esi = esi;
        _sdeDb = sdeDb;

        SelectedStructure = _structureSettings.DefaultStructure ?? _structureSettings.Structures.FirstOrDefault();

        InitializeAxes();
        _ = LoadMarketBrowserAsync();
        RestorePersistedState();
    }

    // --- Browser toggle ---

    [RelayCommand]
    private void ToggleBrowser()
    {
        ShowBrowser = !ShowBrowser;
        OnPropertyChanged(nameof(BrowserToggleText));
    }

    // --- Market browser: load items from synced market data ---

    private async Task LoadMarketBrowserAsync()
    {
        if (_marketRepository is null || SelectedStructure is null) return;

        try
        {
            var structureId = SelectedStructure.StructureId;
            var hasData = await Task.Run(() => _marketRepository.HasData(structureId));
            if (!hasData) return;

            var dtos = await Task.Run(() => _marketRepository.GetItemSummariesAsync(structureId));
            _allItems = dtos.Select(d => new MarketItemSummaryRow(d)).ToList();
            HasItems = _allItems.Count > 0;

            await RebuildTreeAsync();
        }
        catch (Exception ex)
        {
            StatusBarText = $"Failed to load market items: {ex.Message}";
            StatusBarTextChanged?.Invoke();
        }
    }

    partial void OnSearchTextChanged(string value)
    {
        _searchCts?.Cancel();
        _searchCts = new CancellationTokenSource();
        _ = DebouncedSearchAsync(_searchCts.Token);
    }

    private async Task DebouncedSearchAsync(CancellationToken ct)
    {
        try { await Task.Delay(500, ct); }
        catch (TaskCanceledException) { return; }

        await RebuildTreeAsync(ct);
    }

    private async Task RebuildTreeAsync(CancellationToken ct = default)
    {
        if (_allItems.Count == 0) return;

        var searchText = SearchText?.Trim() ?? "";
        var items = _allItems;

        var tree = await Task.Run(() =>
        {
            if (string.IsNullOrEmpty(searchText))
                return MarketCategoryNode.BuildTree(items);

            var tokens = searchText.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var (filtered, _) = MarketCategoryNode.BuildFilteredTree(
                items, tokens, SearchHelpers.FuzzyMatch, maxResults: 200);
            return filtered;
        }, ct);

        if (ct.IsCancellationRequested) return;

        CategoryNodes = tree;
    }

    partial void OnSelectedNodeChanged(MarketCategoryNode? value)
    {
        if (value?.Item is not null)
        {
            _ = LoadHistoryAsync(value.Item.TypeId, value.Item.TypeName);
        }
    }

    partial void OnSelectedStructureChanged(KnownStructure? value)
    {
        // Reload browser items for new structure
        _ = LoadMarketBrowserAsync();

        if (_currentTypeId > 0 && value is not null)
        {
            _ = LoadHistoryAsync(_currentTypeId, SelectedItemName ?? "");
        }
    }

    partial void OnSelectedDaysChanged(int value)
    {
        if (_currentTypeId > 0)
        {
            _ = LoadHistoryAsync(_currentTypeId, SelectedItemName ?? "");
        }
    }

    // --- Chart loading ---

    private void InitializeAxes()
    {
        var labelPaint = new SolidColorPaint(SKColors.LightGray);
        var separatorPaint = new SolidColorPaint(new SKColor(40, 40, 40));

        var dayTicks = TimeSpan.FromDays(1).Ticks;

        PriceXAxes =
        [
            new Axis
            {
                Labeler = value => FormatTicksAsDate(value),
                LabelsRotation = -45,
                LabelsPaint = labelPaint,
                SeparatorsPaint = separatorPaint,
                TextSize = 11,
                UnitWidth = dayTicks,
                MinStep = dayTicks
            }
        ];

        PriceYAxes =
        [
            new Axis
            {
                Labeler = value => value.ToString("N0") + " ISK",
                LabelsPaint = labelPaint,
                SeparatorsPaint = separatorPaint,
                TextSize = 11,
                Position = LiveChartsCore.Measure.AxisPosition.End
            }
        ];

        VolumeXAxes =
        [
            new Axis
            {
                Labeler = value => FormatTicksAsDate(value),
                LabelsRotation = -45,
                LabelsPaint = labelPaint,
                SeparatorsPaint = separatorPaint,
                TextSize = 11,
                UnitWidth = dayTicks,
                MinStep = dayTicks
            }
        ];

        VolumeYAxes =
        [
            new Axis
            {
                Labeler = value => FormatVolume(value),
                LabelsPaint = labelPaint,
                SeparatorsPaint = separatorPaint,
                TextSize = 11,
                Position = LiveChartsCore.Measure.AxisPosition.End
            }
        ];
    }

    private static string FormatTicksAsDate(double ticks)
    {
        try
        {
            var dt = new DateTime((long)ticks);
            return dt.ToString("MMM dd");
        }
        catch
        {
            return "";
        }
    }

    private async Task LoadHistoryAsync(long typeId, string typeName)
    {
        if (SelectedStructure is null) return;

        var regionId = SelectedStructure.RegionId.Value;
        if (regionId == 0)
        {
            StatusBarText = "Selected structure has no region — cannot load history";
            StatusBarTextChanged?.Invoke();
            return;
        }

        _currentTypeId = typeId;
        _currentRegionId = regionId;
        SelectedItemName = typeName;
        SelectedItemIconUrl = $"https://images.evetech.net/types/{typeId}/icon?size=64";
        IsLoading = true;
        StatusBarText = $"Loading history for {typeName}...";
        StatusBarTextChanged?.Invoke();

        try
        {
            // Fetch from ESI if stale (same pattern as TradeAdvisorViewModel)
            if (_esi is not null)
            {
                var staleTypes = await Task.Run(() =>
                    _marketHistoryRepository.GetStaleTypeIdsAsync(
                        regionId, [typeId], TimeSpan.FromHours(23)));

                if (staleTypes.Count > 0)
                {
                    StatusBarText = $"Fetching fresh history from ESI for {typeName}...";
                    StatusBarTextChanged?.Invoke();

                    var history = await _esi.Market.ListHistoricalMarketStatisticsInRegion(
                        new RegionId(regionId), new TypeId(typeId));

                    var entries = history
                        .Select(h => new MarketHistoryEntry
                        {
                            EntryDate = h.EntryDate.ToString("yyyy-MM-dd"),
                            Average = h.Average,
                            Highest = h.Highest,
                            Lowest = h.Lowest,
                            OrderCount = h.OrderCount,
                            Volume = h.Volume
                        })
                        .ToList();

                    await _marketHistoryRepository.UpsertHistoryAsync(regionId, typeId, entries);
                }
            }

            // Load from local DB
            var historyEntries = await Task.Run(() =>
                _marketHistoryRepository.GetHistoryForTypeAsync(regionId, typeId, SelectedDays));

            if (historyEntries.Count == 0)
            {
                StatusBarText = $"No history data available for {typeName}";
                StatusBarTextChanged?.Invoke();
                ClearChart();
                return;
            }

            BuildChart(historyEntries, typeName);
            SaveState();

            StatusBarText = $"{typeName} — {historyEntries.Count} days of history";
            StatusBarTextChanged?.Invoke();
        }
        catch (Exception ex)
        {
            StatusBarText = $"Failed to load history: {ex.Message}";
            StatusBarTextChanged?.Invoke();
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void BuildChart(List<MarketHistoryEntry> entries, string typeName)
    {
        var candlestickValues = new List<FinancialPoint>();
        var volumeValues = new List<WeightedPoint>();

        for (var i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            var date = entry.EntryDate; // YYYY-MM-DD

            // Open = previous day's average (or current day's lowest for first entry)
            var open = i > 0 ? entries[i - 1].Average : entry.Lowest;
            var close = entry.Average;
            var high = entry.Highest;
            var low = entry.Lowest;

            var dateTime = DateTime.TryParseExact(date, "yyyy-MM-dd", null,
                System.Globalization.DateTimeStyles.None, out var dt) ? dt : DateTime.UtcNow;
            candlestickValues.Add(new FinancialPoint(dateTime, high, open, close, low));
            volumeValues.Add(new WeightedPoint(dateTime.Ticks, entry.Volume, 1));
        }

        var upColor = new SKColor(76, 175, 80);   // green
        var downColor = new SKColor(244, 67, 54); // red

        CandlestickSeries =
        [
            new CandlesticksSeries<FinancialPoint>
            {
                Values = candlestickValues,
                MaxBarWidth = 20,
                UpFill = new SolidColorPaint(upColor),
                UpStroke = new SolidColorPaint(upColor) { StrokeThickness = 1 },
                DownFill = new SolidColorPaint(downColor),
                DownStroke = new SolidColorPaint(downColor) { StrokeThickness = 1 },
            }
        ];

        VolumeSeries =
        [
            new ColumnSeries<WeightedPoint>
            {
                Values = volumeValues,
                MaxBarWidth = 20,
                Fill = new SolidColorPaint(new SKColor(100, 149, 237, 180)),
                Stroke = null,
                Padding = 1,
            }
        ];

        var avgPrice = entries.Average(e => e.Average);
        var minPrice = entries.Min(e => e.Lowest);
        var maxPrice = entries.Max(e => e.Highest);
        var latestPrice = entries.Last().Average;
        PriceStatsText = $"Latest: {latestPrice:N2} ISK  |  Avg: {avgPrice:N2}  |  Low: {minPrice:N2}  |  High: {maxPrice:N2}";

        var avgVolume = entries.Average(e => e.Volume);
        var totalVolume = entries.Sum(e => e.Volume);
        VolumeStatsText = $"Avg Daily: {FormatVolume(avgVolume)}  |  Total: {FormatVolume(totalVolume)}  |  Days: {entries.Count}";

        InitializeAxes();
    }

    private void ClearChart()
    {
        CandlestickSeries = [];
        VolumeSeries = [];
        PriceStatsText = "";
        VolumeStatsText = "";
    }

    private static string FormatVolume(double value)
    {
        return value switch
        {
            >= 1_000_000_000 => $"{value / 1_000_000_000:N1}B",
            >= 1_000_000 => $"{value / 1_000_000:N1}M",
            >= 1_000 => $"{value / 1_000:N1}K",
            _ => value.ToString("N0")
        };
    }

    /// <summary>
    /// Allows external navigation to pre-load a specific item (e.g., from watchlist or structure orders).
    /// </summary>
    public void LoadItem(long typeId, string typeName)
    {
        _ = LoadHistoryAsync(typeId, typeName);
    }

    // --- State persistence ---

    private void SaveState()
    {
        if (_preferencesService is null) return;

        var prefs = _preferencesService.Preferences;
        prefs.LastPriceHistoryTypeId = _currentTypeId > 0 ? _currentTypeId : null;
        prefs.LastPriceHistoryTypeName = SelectedItemName;
        prefs.LastPriceHistoryStructureId = SelectedStructure?.StructureId.Value;
        prefs.LastPriceHistoryDays = SelectedDays;

        if (prefs.PersistViewSelections)
            _preferencesService.Save();
    }

    private void RestorePersistedState()
    {
        if (_preferencesService is null) return;

        var prefs = _preferencesService.Preferences;
        if (!prefs.PersistViewSelections) return;
        if (!prefs.LastPriceHistoryTypeId.HasValue || string.IsNullOrEmpty(prefs.LastPriceHistoryTypeName)) return;

        if (prefs.LastPriceHistoryStructureId.HasValue)
        {
            var structure = _structureSettings.Structures.FirstOrDefault(
                s => s.StructureId.Value == prefs.LastPriceHistoryStructureId.Value);
            if (structure is not null)
                SelectedStructure = structure;
        }

        if (prefs.LastPriceHistoryDays.HasValue && DayOptions.Contains(prefs.LastPriceHistoryDays.Value))
            SelectedDays = prefs.LastPriceHistoryDays.Value;

        _ = LoadHistoryAsync(prefs.LastPriceHistoryTypeId.Value, prefs.LastPriceHistoryTypeName);
    }
}
