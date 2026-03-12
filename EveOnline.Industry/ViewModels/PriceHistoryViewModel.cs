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
using LiveChartsCore.SkiaSharpView.Painting.Effects;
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
    private ISeries[] _oscillatorSeries = [];

    [ObservableProperty]
    private Axis[] _priceXAxes = [];

    [ObservableProperty]
    private Axis[] _priceYAxes = [];

    [ObservableProperty]
    private Axis[] _volumeXAxes = [];

    [ObservableProperty]
    private Axis[] _volumeYAxes = [];

    [ObservableProperty]
    private Axis[] _oscillatorXAxes = [];

    [ObservableProperty]
    private Axis[] _oscillatorYAxes = [];

    [ObservableProperty]
    private string _priceStatsText = "";

    [ObservableProperty]
    private string _volumeStatsText = "";

    [ObservableProperty]
    private KnownStructure? _selectedStructure;

    // --- Indicator toggles (4.1 Price Overlays) ---

    [ObservableProperty]
    private bool _showSma20;

    [ObservableProperty]
    private bool _showSma50;

    [ObservableProperty]
    private bool _showEma12;

    [ObservableProperty]
    private bool _showEma26;

    [ObservableProperty]
    private bool _showBollingerBands;

    [ObservableProperty]
    private bool _showParabolicSar;

    [ObservableProperty]
    private bool _showDonchianChannels;

    // --- Lower indicator panel selection ---

    [ObservableProperty]
    private string _selectedIndicator = "None";

    [ObservableProperty]
    private bool _showIndicatorPanel;

    [ObservableProperty]
    private bool _showVolumeChart = true;

    [ObservableProperty]
    private bool _isResizing;

    public bool ShowLowerPanel => ShowIndicatorPanel || ShowVolumeChart;
    public bool ShowIndicatorPlaceholder => ShowIndicatorPanel && IsResizing;
    public bool ShowVolumePlaceholder => ShowVolumeChart && IsResizing;

    public List<string> IndicatorOptions { get; } =
    [
        "None",
        "RSI",
        "MACD",
        "Stochastic",
        "ROC",
        "CCI",
        "ADX",
        "ATR",
        "BB Width",
        "Hist. Volatility",
        "OBV",
        "VPT",
        "ISK Velocity",
        "Order Count"
    ];

    public string BrowserToggleText => ShowBrowser ? "Hide Browser" : "Show Browser";

    public ObservableCollection<KnownStructure> Structures => _structureSettings.Structures;

    public List<int> DayOptions { get; } = [30, 60, 90, 180, 365];

    public event Action? StatusBarTextChanged;

    private CancellationTokenSource? _searchCts;
    private bool _initializing;
    private long _currentTypeId;
    private long _currentRegionId;
    private List<MarketItemSummaryRow> _allItems = [];
    private List<MarketHistoryEntry> _lastEntries = [];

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

        _initializing = true;
        SelectedStructure = _structureSettings.DefaultStructure ?? _structureSettings.Structures.FirstOrDefault();
        InitializeAxes();
        RestorePersistedState();
        _initializing = false;

        _ = InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        await LoadMarketBrowserAsync();

        if (_currentTypeId > 0)
            await LoadHistoryAsync(_currentTypeId, SelectedItemName ?? "");
    }

    // --- Browser toggle ---

    [RelayCommand]
    private void ToggleBrowser()
    {
        ShowBrowser = !ShowBrowser;
        OnPropertyChanged(nameof(BrowserToggleText));
    }

    // --- Indicator toggle changed handlers ---

    partial void OnShowSma20Changed(bool value) => RebuildIndicators();
    partial void OnShowSma50Changed(bool value) => RebuildIndicators();
    partial void OnShowEma12Changed(bool value) => RebuildIndicators();
    partial void OnShowEma26Changed(bool value) => RebuildIndicators();
    partial void OnShowBollingerBandsChanged(bool value) => RebuildIndicators();
    partial void OnShowParabolicSarChanged(bool value) => RebuildIndicators();
    partial void OnShowDonchianChannelsChanged(bool value) => RebuildIndicators();

    partial void OnSelectedIndicatorChanged(string value)
    {
        ShowIndicatorPanel = value != "None";
        RebuildIndicators();
    }

    partial void OnShowIndicatorPanelChanged(bool value)
    {
        OnPropertyChanged(nameof(ShowLowerPanel));
    }

    partial void OnShowVolumeChartChanged(bool value)
    {
        OnPropertyChanged(nameof(ShowLowerPanel));

        if (!_initializing)
            SaveState();
    }

    partial void OnIsResizingChanged(bool value)
    {
        OnPropertyChanged(nameof(ShowIndicatorPlaceholder));
        OnPropertyChanged(nameof(ShowVolumePlaceholder));
    }

    private void RebuildIndicators()
    {
        if (_lastEntries.Count == 0) return;
        BuildChart(_lastEntries, SelectedItemName ?? "");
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
        if (_initializing) return;

        _ = LoadMarketBrowserAsync();

        if (_currentTypeId > 0 && value is not null)
        {
            _ = LoadHistoryAsync(_currentTypeId, SelectedItemName ?? "");
        }
    }

    partial void OnSelectedDaysChanged(int value)
    {
        if (_initializing) return;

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

        OscillatorXAxes =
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

        OscillatorYAxes =
        [
            new Axis
            {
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

            _lastEntries = historyEntries;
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
        // Extract raw arrays for indicator calculations
        var dates = new DateTime[entries.Count];
        var averages = new double[entries.Count];
        var highs = new double[entries.Count];
        var lows = new double[entries.Count];
        var volumes = new double[entries.Count];
        var orderCounts = new double[entries.Count];

        var candlestickValues = new List<FinancialPoint>();
        var volumeValues = new List<WeightedPoint>();

        for (var i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            var dateTime = DateTime.TryParseExact(entry.EntryDate, "yyyy-MM-dd", null,
                System.Globalization.DateTimeStyles.None, out var dt) ? dt : DateTime.UtcNow;

            dates[i] = dateTime;
            averages[i] = entry.Average;
            highs[i] = entry.Highest;
            lows[i] = entry.Lowest;
            volumes[i] = entry.Volume;
            orderCounts[i] = entry.OrderCount;

            var open = i > 0 ? entries[i - 1].Average : entry.Lowest;
            candlestickValues.Add(new FinancialPoint(dateTime, entry.Highest, open, entry.Average, entry.Lowest));
            volumeValues.Add(new WeightedPoint(dateTime.Ticks, entry.Volume, 1));
        }

        // --- Build price series (candlesticks + overlays) ---
        var upColor = new SKColor(76, 175, 80);
        var downColor = new SKColor(244, 67, 54);

        var priceSeries = new List<ISeries>
        {
            new CandlesticksSeries<FinancialPoint>
            {
                Values = candlestickValues,
                MaxBarWidth = 20,
                UpFill = new SolidColorPaint(upColor),
                UpStroke = new SolidColorPaint(upColor) { StrokeThickness = 1 },
                DownFill = new SolidColorPaint(downColor),
                DownStroke = new SolidColorPaint(downColor) { StrokeThickness = 1 },
            }
        };

        // 4.1 Price Overlays
        if (ShowSma20)
            AddOverlayLine(priceSeries, dates, TechnicalIndicators.Sma(averages, 20),
                "SMA 20", new SKColor(255, 235, 59)); // Yellow

        if (ShowSma50)
            AddOverlayLine(priceSeries, dates, TechnicalIndicators.Sma(averages, 50),
                "SMA 50", new SKColor(255, 152, 0)); // Orange

        if (ShowEma12)
            AddOverlayLine(priceSeries, dates, TechnicalIndicators.Ema(averages, 12),
                "EMA 12", new SKColor(0, 188, 212)); // Cyan

        if (ShowEma26)
            AddOverlayLine(priceSeries, dates, TechnicalIndicators.Ema(averages, 26),
                "EMA 26", new SKColor(233, 30, 99)); // Pink

        if (ShowBollingerBands)
        {
            var (bbUpper, bbMiddle, bbLower) = TechnicalIndicators.BollingerBands(averages);
            var dashEffect = new DashEffect([6f, 4f]);

            AddOverlayLine(priceSeries, dates, bbUpper, "BB Upper",
                new SKColor(158, 158, 158), 1f, dashEffect);
            AddOverlayLine(priceSeries, dates, bbMiddle, "BB Mid",
                new SKColor(100, 149, 237), 1f);
            AddOverlayLine(priceSeries, dates, bbLower, "BB Lower",
                new SKColor(158, 158, 158), 1f, dashEffect);
        }

        if (ShowParabolicSar)
        {
            var sar = TechnicalIndicators.ParabolicSar(highs, lows);
            var sarPoints = new List<ObservablePoint>();
            for (var i = 0; i < dates.Length; i++)
            {
                if (!double.IsNaN(sar[i]))
                    sarPoints.Add(new ObservablePoint(dates[i].Ticks, sar[i]));
            }

            priceSeries.Add(new ScatterSeries<ObservablePoint>
            {
                Values = sarPoints,
                GeometrySize = 4,
                Fill = new SolidColorPaint(new SKColor(255, 255, 255, 180)),
                Stroke = null,
                Name = "PSAR",
                IsVisibleAtLegend = false,
            });
        }

        if (ShowDonchianChannels)
        {
            var (dcUpper, dcLower) = TechnicalIndicators.DonchianChannels(highs, lows);
            var dashEffect = new DashEffect([4f, 4f]);

            AddOverlayLine(priceSeries, dates, dcUpper, "DC Upper",
                new SKColor(0, 150, 136), 1f, dashEffect);
            AddOverlayLine(priceSeries, dates, dcLower, "DC Lower",
                new SKColor(0, 150, 136), 1f, dashEffect);
        }

        CandlestickSeries = priceSeries.ToArray();

        // --- Build volume series ---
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

        // --- Build oscillator / lower indicator panel ---
        BuildOscillatorPanel(dates, averages, highs, lows, volumes, orderCounts);

        // --- Stats text ---
        var avgPrice = entries.Average(e => e.Average);
        var minPrice = entries.Min(e => e.Lowest);
        var maxPrice = entries.Max(e => e.Highest);
        var latestPrice = entries.Last().Average;
        PriceStatsText = $"Latest: {latestPrice:N2} ISK  |  Avg: {avgPrice:N2}  |  Low: {minPrice:N2}  |  High: {maxPrice:N2}";

        var avgVolume = entries.Average(e => e.Volume);
        var totalVolume = entries.Sum(e => e.Volume);
        VolumeStatsText = $"Avg Daily: {FormatVolume(avgVolume)}  |  Total: {FormatVolume(totalVolume)}  |  Days: {entries.Count}";
    }

    private static void AddOverlayLine(List<ISeries> series, DateTime[] dates, double[] values,
        string name, SKColor color, float strokeWidth = 2f, PathEffect? dashEffect = null)
    {
        var points = new List<ObservablePoint>();
        for (var i = 0; i < dates.Length; i++)
        {
            if (!double.IsNaN(values[i]))
                points.Add(new ObservablePoint(dates[i].Ticks, values[i]));
        }

        if (points.Count == 0) return;

        var paint = new SolidColorPaint(color) { StrokeThickness = strokeWidth };
        if (dashEffect is not null)
            paint.PathEffect = dashEffect;

        series.Add(new LineSeries<ObservablePoint>
        {
            Values = points,
            GeometrySize = 0,
            Fill = null,
            Stroke = paint,
            Name = name,
            LineSmoothness = 0,
            IsVisibleAtLegend = false,
        });
    }

    private void BuildOscillatorPanel(DateTime[] dates, double[] averages,
        double[] highs, double[] lows, double[] volumes, double[] orderCounts)
    {
        if (SelectedIndicator == "None" || dates.Length == 0)
        {
            OscillatorSeries = [];
            ShowIndicatorPanel = false;
            return;
        }

        ShowIndicatorPanel = true;
        var oscSeries = new List<ISeries>();

        switch (SelectedIndicator)
        {
            case "RSI":
            {
                var rsi = TechnicalIndicators.Rsi(averages);
                AddOscillatorLine(oscSeries, dates, rsi, "RSI", new SKColor(255, 235, 59));
                // Add overbought/oversold reference lines
                AddHorizontalRef(oscSeries, dates, 70, "Overbought", new SKColor(244, 67, 54, 100));
                AddHorizontalRef(oscSeries, dates, 30, "Oversold", new SKColor(76, 175, 80, 100));
                break;
            }
            case "MACD":
            {
                var (macdLine, signal, histogram) = TechnicalIndicators.Macd(averages);
                AddOscillatorLine(oscSeries, dates, macdLine, "MACD", new SKColor(100, 149, 237));
                AddOscillatorLine(oscSeries, dates, signal, "Signal", new SKColor(255, 152, 0));
                // Histogram as columns
                var histPoints = new List<ObservablePoint>();
                for (var i = 0; i < dates.Length; i++)
                {
                    if (!double.IsNaN(histogram[i]))
                        histPoints.Add(new ObservablePoint(dates[i].Ticks, histogram[i]));
                }

                if (histPoints.Count > 0)
                {
                    oscSeries.Add(new ColumnSeries<ObservablePoint>
                    {
                        Values = histPoints,
                        Fill = new SolidColorPaint(new SKColor(76, 175, 80, 120)),
                        Stroke = null,
                        MaxBarWidth = 8,
                        Padding = 1,
                        Name = "Histogram",
                        IsVisibleAtLegend = false,
                    });
                }

                break;
            }
            case "Stochastic":
            {
                var (k, d) = TechnicalIndicators.Stochastic(highs, lows, averages);
                AddOscillatorLine(oscSeries, dates, k, "%K", new SKColor(100, 149, 237));
                AddOscillatorLine(oscSeries, dates, d, "%D", new SKColor(255, 152, 0));
                AddHorizontalRef(oscSeries, dates, 80, "Overbought", new SKColor(244, 67, 54, 100));
                AddHorizontalRef(oscSeries, dates, 20, "Oversold", new SKColor(76, 175, 80, 100));
                break;
            }
            case "ROC":
            {
                var roc = TechnicalIndicators.Roc(averages);
                AddOscillatorLine(oscSeries, dates, roc, "ROC", new SKColor(0, 188, 212));
                AddHorizontalRef(oscSeries, dates, 0, "Zero", new SKColor(158, 158, 158, 100));
                break;
            }
            case "CCI":
            {
                var cci = TechnicalIndicators.Cci(highs, lows, averages);
                AddOscillatorLine(oscSeries, dates, cci, "CCI", new SKColor(156, 39, 176));
                AddHorizontalRef(oscSeries, dates, 100, "+100", new SKColor(244, 67, 54, 100));
                AddHorizontalRef(oscSeries, dates, -100, "-100", new SKColor(76, 175, 80, 100));
                break;
            }
            case "ADX":
            {
                var (adx, plusDi, minusDi) = TechnicalIndicators.Adx(highs, lows, averages);
                AddOscillatorLine(oscSeries, dates, adx, "ADX", new SKColor(255, 235, 59));
                AddOscillatorLine(oscSeries, dates, plusDi, "+DI", new SKColor(76, 175, 80));
                AddOscillatorLine(oscSeries, dates, minusDi, "-DI", new SKColor(244, 67, 54));
                AddHorizontalRef(oscSeries, dates, 25, "Trending", new SKColor(158, 158, 158, 100));
                break;
            }
            case "ATR":
            {
                var atr = TechnicalIndicators.Atr(highs, lows, averages);
                AddOscillatorLine(oscSeries, dates, atr, "ATR", new SKColor(255, 152, 0));
                break;
            }
            case "BB Width":
            {
                var bbw = TechnicalIndicators.BollingerBandWidth(averages);
                AddOscillatorLine(oscSeries, dates, bbw, "BB Width %", new SKColor(156, 39, 176));
                break;
            }
            case "Hist. Volatility":
            {
                var hv = TechnicalIndicators.HistoricalVolatility(averages);
                AddOscillatorLine(oscSeries, dates, hv, "Hist. Vol %", new SKColor(233, 30, 99));
                break;
            }
            case "OBV":
            {
                var obv = TechnicalIndicators.Obv(averages, volumes);
                AddOscillatorLine(oscSeries, dates, obv, "OBV", new SKColor(0, 150, 136));
                break;
            }
            case "VPT":
            {
                var vpt = TechnicalIndicators.Vpt(averages, volumes);
                AddOscillatorLine(oscSeries, dates, vpt, "VPT", new SKColor(121, 85, 72));
                break;
            }
            case "ISK Velocity":
            {
                var iskVel = TechnicalIndicators.IskVelocity(averages, volumes);
                AddOscillatorLine(oscSeries, dates, iskVel, "ISK Velocity", new SKColor(255, 193, 7));
                break;
            }
            case "Order Count":
            {
                var ocPoints = new List<WeightedPoint>();
                for (var i = 0; i < dates.Length; i++)
                    ocPoints.Add(new WeightedPoint(dates[i].Ticks, orderCounts[i], 1));

                oscSeries.Add(new ColumnSeries<WeightedPoint>
                {
                    Values = ocPoints,
                    Fill = new SolidColorPaint(new SKColor(100, 149, 237, 160)),
                    Stroke = null,
                    MaxBarWidth = 12,
                    Padding = 1,
                    Name = "Order Count",
                    IsVisibleAtLegend = false,
                });
                break;
            }
        }

        OscillatorSeries = oscSeries.ToArray();
    }

    private static void AddOscillatorLine(List<ISeries> series, DateTime[] dates,
        double[] values, string name, SKColor color)
    {
        var points = new List<ObservablePoint>();
        for (var i = 0; i < dates.Length; i++)
        {
            if (!double.IsNaN(values[i]))
                points.Add(new ObservablePoint(dates[i].Ticks, values[i]));
        }

        if (points.Count == 0) return;

        series.Add(new LineSeries<ObservablePoint>
        {
            Values = points,
            GeometrySize = 0,
            Fill = null,
            Stroke = new SolidColorPaint(color) { StrokeThickness = 2 },
            Name = name,
            LineSmoothness = 0,
            IsVisibleAtLegend = false,
        });
    }

    private static void AddHorizontalRef(List<ISeries> series, DateTime[] dates,
        double value, string name, SKColor color)
    {
        if (dates.Length < 2) return;

        var points = new List<ObservablePoint>
        {
            new(dates[0].Ticks, value),
            new(dates[^1].Ticks, value)
        };

        series.Add(new LineSeries<ObservablePoint>
        {
            Values = points,
            GeometrySize = 0,
            Fill = null,
            Stroke = new SolidColorPaint(color)
            {
                StrokeThickness = 1,
                PathEffect = new DashEffect([4f, 4f])
            },
            Name = name,
            LineSmoothness = 0,
            IsVisibleAtLegend = false,
        });
    }

    private void ClearChart()
    {
        _lastEntries = [];
        CandlestickSeries = [];
        VolumeSeries = [];
        OscillatorSeries = [];
        ShowIndicatorPanel = false;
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

    /// <summary>
    /// Forces LiveCharts to re-render by re-assigning all Series arrays.
    /// Call after layout changes that transition charts from 0-height to visible.
    /// </summary>
    public void RefreshCharts()
    {
        if (_lastEntries.Count > 0)
            BuildChart(_lastEntries, SelectedItemName ?? "");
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
        prefs.LastPriceHistoryShowVolume = ShowVolumeChart;

        if (prefs.PersistViewSelections)
            _preferencesService.Save();
    }

    private void RestorePersistedState()
    {
        if (_preferencesService is null) return;

        var prefs = _preferencesService.Preferences;
        if (!prefs.PersistViewSelections) return;
        if (!prefs.LastPriceHistoryTypeId.HasValue || string.IsNullOrEmpty(prefs.LastPriceHistoryTypeName)) return;

        // Capture values before property setters trigger SaveState (which can null out prefs)
        var typeId = prefs.LastPriceHistoryTypeId.Value;
        var typeName = prefs.LastPriceHistoryTypeName;

        if (prefs.LastPriceHistoryStructureId.HasValue)
        {
            var structure = _structureSettings.Structures.FirstOrDefault(
                s => s.StructureId.Value == prefs.LastPriceHistoryStructureId.Value);
            if (structure is not null)
                SelectedStructure = structure;
        }

        if (prefs.LastPriceHistoryDays.HasValue && DayOptions.Contains(prefs.LastPriceHistoryDays.Value))
            SelectedDays = prefs.LastPriceHistoryDays.Value;

        if (prefs.LastPriceHistoryShowVolume.HasValue)
            ShowVolumeChart = prefs.LastPriceHistoryShowVolume.Value;

        // Set state for InitializeAsync to pick up — don't fire async loads during init
        _currentTypeId = typeId;
        SelectedItemName = typeName;
    }
}
