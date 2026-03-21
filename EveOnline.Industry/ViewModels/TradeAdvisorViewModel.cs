using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Collections;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EveOnline.Core.Ids;
using EveOnline.Esi.Client;
using EveOnline.Industry.Domain.Aggregates.MarketHistory;
using EveOnline.Industry.Domain.Repositories;
using EveOnline.Industry.Domain.ValueObjects;
using EveOnline.Industry.Helpers;
using EveOnline.Industry.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace EveOnline.Industry.ViewModels;

public record RankByOption(string DisplayName, string Value)
{
    public override string ToString() => DisplayName;
}

public partial class TradeAdvisorViewModel : ViewModelBase, IStatusProvider
{
    private readonly ILogger<TradeAdvisorViewModel> _logger;
    private readonly StructureSettingsService _structureSettings;
    private readonly UserPreferencesService _preferencesService;
    private readonly IStructureMarketRepository _repository;
    private readonly HaulingRateService? _haulingRateService;
    private readonly IMarketHistoryRepository? _marketHistoryRepository;
    private readonly EsiClient? _esi;
    private readonly ClipboardService? _clipboardService;
    private readonly WatchlistService? _watchlistService;

    private PriceCompareType _sourcePriceType;
    private PriceCompareType _destPriceType;
    private CancellationTokenSource? _searchCts;

    // Inputs
    [ObservableProperty] private KnownStructure? _sourceStructure;
    [ObservableProperty] private KnownStructure? _destStructure;
    [ObservableProperty] private HaulingRoute? _selectedHaulingRoute;
    [ObservableProperty] private string? _budgetText;
    [ObservableProperty] private string? _resultCountText;
    [ObservableProperty] private RankByOption _selectedRankBy;
    [ObservableProperty] private bool _isSingleItemMode = true;

    // State
    [ObservableProperty] private bool _isLoading;
    [ObservableProperty] private string? _errorMessage;
    [ObservableProperty] private string? _statusText;

    // Results
    [ObservableProperty] private DataGridCollectionView? _resultsView;
    [ObservableProperty] private string? _searchText;

    public ObservableCollection<TradeAdvisorResult> Results { get; } = new();

    // Cargo manifest summary (multi-item mode)
    [ObservableProperty] private bool _showManifestSummary;
    [ObservableProperty] private string? _manifestItemCount;
    [ObservableProperty] private string? _manifestCargoUsed;
    [ObservableProperty] private string? _manifestBudgetUsed;
    [ObservableProperty] private string? _manifestTotalProfit;
    [ObservableProperty] private string? _manifestRoi;

    // Collections
    public ObservableCollection<KnownStructure> Structures => _structureSettings.Structures;
    public ObservableCollection<HaulingRoute> HaulingRoutes => _haulingRateService?.Routes ?? new();

    public static List<RankByOption> RankByOptions { get; } =
    [
        new("Net Profit", "NetProfit"),
        new("ROI %", "Roi"),
        new("ISK / m\u00b3", "IskPerM3"),
        new("ISK / Day", "IskPerDay"),
    ];

    // IStatusProvider
    public string StatusBarText => StatusText ?? "";
    public event Action? StatusBarTextChanged;

    public TradeAdvisorViewModel(
        StructureSettingsService structureSettings,
        UserPreferencesService preferencesService,
        IStructureMarketRepository repository,
        HaulingRateService? haulingRateService = null,
        IMarketHistoryRepository? marketHistoryRepository = null,
        EsiClient? esi = null,
        ClipboardService? clipboardService = null,
        WatchlistService? watchlistService = null,
        ILogger<TradeAdvisorViewModel>? logger = null)
    {
        _logger = logger ?? NullLogger<TradeAdvisorViewModel>.Instance;
        _structureSettings = structureSettings;
        _preferencesService = preferencesService;
        _repository = repository;
        _haulingRateService = haulingRateService;
        _marketHistoryRepository = marketHistoryRepository;
        _esi = esi;
        _clipboardService = clipboardService;
        _watchlistService = watchlistService;

        var prefs = preferencesService.Preferences;
        var settings = prefs.TradeAdvisor;

        // Restore rank by
        _selectedRankBy = RankByOptions.FirstOrDefault(r => r.Value == settings.RankBy)
                          ?? RankByOptions[0];

        // Restore mode
        _isSingleItemMode = settings.Mode != "FillCargo";

        // Restore budget, result count
        _budgetText = settings.MaxBudget?.ToString("N0");
        _resultCountText = settings.ResultCount.ToString();

        // Restore hauling route
        if (prefs.SelectedHaulingRouteId is not null && _haulingRateService is not null)
        {
            _selectedHaulingRoute = _haulingRateService.Routes
                .FirstOrDefault(r => r.Id == prefs.SelectedHaulingRouteId);
        }

        // Restore last comparison pair
        if (prefs.LastCompareSourceId.HasValue)
        {
            var src = Structures.FirstOrDefault(s => s.StructureId.Value == prefs.LastCompareSourceId.Value);
            if (src is not null) _sourceStructure = src;
        }

        if (prefs.LastCompareDestId.HasValue)
        {
            var dst = Structures.FirstOrDefault(s => s.StructureId.Value == prefs.LastCompareDestId.Value);
            if (dst is not null) _destStructure = dst;
        }

        // Fallback
        if (_sourceStructure is null && Structures.Count >= 1) _sourceStructure = Structures[0];
        if (_destStructure is null && Structures.Count >= 2) _destStructure = Structures[1];
    }

    partial void OnStatusTextChanged(string? value)
    {
        StatusBarTextChanged?.Invoke();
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
            await Task.Delay(500, token);
            if (!token.IsCancellationRequested)
                ResultsView?.Refresh();
        }
        catch (TaskCanceledException) { }
    }

    private void UpdatePriceTypes()
    {
        _sourcePriceType = SourceStructure?.SourceComparePrice ?? PriceCompareType.LowestSell;
        _destPriceType = DestStructure?.DestComparePrice ?? PriceCompareType.LowestSell;
    }

    private void SaveSettings()
    {
        var settings = _preferencesService.Preferences.TradeAdvisor;
        settings.MaxBudget = TryParseDouble(BudgetText);
        settings.ResultCount = int.TryParse(ResultCountText, out var rc) && rc > 0 ? rc : 10;
        settings.RankBy = SelectedRankBy.Value;
        settings.Mode = IsSingleItemMode ? "SingleItem" : "FillCargo";
        _preferencesService.Save();
    }

    [RelayCommand]
    private async Task FindTrades()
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
            ShowManifestSummary = false;

            SaveSettings();
            UpdatePriceTypes();

            var excluded = _preferencesService.Preferences.ExcludedTypeIds;
            var brokerPct = _preferencesService.Preferences.DefaultBrokerFeePercent / 100.0;
            var taxPct = _preferencesService.Preferences.DefaultSalesTaxPercent / 100.0;
            var maxBudget = TryParseDouble(BudgetText) ?? double.MaxValue;
            var cargoCapacity = SelectedHaulingRoute?.FullLoadCapacityM3 ?? double.MaxValue;
            var resultCount = int.TryParse(ResultCountText, out var rc) && rc > 0 ? rc : 10;

            StatusText = "Querying market data...";

            var dtos = await Task.Run(() => _repository.CompareStructuresAsync(
                SourceStructure.StructureId.Value,
                DestStructure.StructureId.Value,
                sourceCol: KnownStructure.ToPriceColumn(_sourcePriceType, "s"),
                destCol: KnownStructure.ToPriceColumn(_destPriceType, "d"),
                minMarginPercent: 0.01,
                excludedTypeIds: excluded.Count > 0 ? excluded : null,
                maxResults: 5000));

            // Phase 1: Build raw candidates without volume constraints
            var rawCandidates = new List<TradeAdvisorResult>();

            foreach (var dto in dtos)
            {
                var row = new MarketComparisonRow(dto);
                var buyPrice = row.GetSourcePrice(_sourcePriceType);
                var sellPrice = row.GetDestPrice(_destPriceType);

                if (buyPrice is null or <= 0 || sellPrice is null or <= 0)
                    continue;

                var volumePerUnit = row.Volume ?? 0;
                if (volumePerUnit <= 0) continue;

                var sourceAvailable = row.GetSourceVolume(_sourcePriceType);
                var destAvailable = row.GetDestVolume(_destPriceType);

                // Estimate per-unit total cost including fees to respect budget
                var transportPerUnit = SelectedHaulingRoute is not null
                    ? HaulingRoute.CalculatePerUnitCost(SelectedHaulingRoute, volumePerUnit)
                    : 0.0;
                var feesPctPerUnit = sellPrice.Value * (brokerPct + taxPct);
                var costPerUnit = buyPrice.Value + transportPerUnit + feesPctPerUnit;

                var maxByBudget = costPerUnit > 0 ? (int)Math.Floor(maxBudget / costPerUnit) : int.MaxValue;
                var maxByCargo = (int)Math.Floor(cargoCapacity / volumePerUnit);
                var maxByAvail = (int)sourceAvailable;
                var units = Math.Min(maxByBudget, Math.Min(maxByCargo, maxByAvail));
                if (units <= 0) continue;

                var netMarginPerUnit = sellPrice.Value - costPerUnit;
                if (netMarginPerUnit <= 0) continue;

                rawCandidates.Add(new TradeAdvisorResult
                {
                    TypeId = row.TypeId,
                    TypeName = row.TypeName,
                    Category = string.IsNullOrEmpty(dto.CategoryPath)
                        ? "Unknown"
                        : dto.CategoryPath.Replace("|", " > "),
                    IconUrl = $"https://images.evetech.net/types/{row.TypeId}/icon?size=32",
                    VolumePerUnit = volumePerUnit,
                    Units = units,
                    BuyPricePerUnit = buyPrice.Value,
                    SellPricePerUnit = sellPrice.Value,
                    SourceAvailable = sourceAvailable,
                    DestAvailable = destAvailable
                });
            }

            // Phase 2: Fetch market history for top candidates to get real daily volume
            var destRegionId = DestStructure.RegionId;
            Dictionary<long, double> volumeByType = new();

            if (destRegionId.Value > 0 && _marketHistoryRepository is not null)
            {
                // Take a generous buffer of top candidates by rough profitability
                var topCandidateTypes = rawCandidates
                    .OrderByDescending(c => (c.SellPricePerUnit - c.BuyPricePerUnit) * c.Units)
                    .Take(200)
                    .Select(c => c.TypeId)
                    .Distinct()
                    .ToList();

                // Check which types need fresh data from ESI (stale = > 23h old)
                var staleTypes = await Task.Run(() =>
                    _marketHistoryRepository.GetStaleTypeIdsAsync(
                        destRegionId.Value, topCandidateTypes, TimeSpan.FromHours(23)));

                // Fetch fresh history from ESI for stale types and persist
                if (staleTypes.Count > 0 && _esi is not null)
                {
                    StatusText = $"Fetching trade history for {staleTypes.Count} items...";

                    var semaphore = new SemaphoreSlim(10);
                    var fetched = 0;
                    var fetchTasks = staleTypes.Select(async typeId =>
                    {
                        await semaphore.WaitAsync();
                        try
                        {
                            var history = await _esi.Market.ListHistoricalMarketStatisticsInRegion(
                                destRegionId, new TypeId(typeId));

                            var entries = history.Select(h => new MarketHistoryEntry
                            {
                                RegionId = destRegionId.Value,
                                TypeId = typeId,
                                EntryDate = h.EntryDate.ToString("yyyy-MM-dd"),
                                Average = h.Average,
                                Highest = h.Highest,
                                Lowest = h.Lowest,
                                OrderCount = h.OrderCount,
                                Volume = h.Volume
                            }).ToList();

                            if (entries.Count > 0)
                            {
                                await _marketHistoryRepository.UpsertHistoryAsync(
                                    destRegionId.Value, typeId, entries);
                            }

                            var count = Interlocked.Increment(ref fetched);
                            if (count % 20 == 0)
                                StatusText = $"Fetching trade history... {count}/{staleTypes.Count}";
                        }
                        catch (Exception ex)
                        {
                            _logger.LogDebug(ex, "Failed to fetch history for type {TypeId}", typeId);
                        }
                        finally
                        {
                            semaphore.Release();
                        }
                    });

                    await Task.WhenAll(fetchTasks);
                }

                // Query local DB for avg daily volume (uses all persisted history)
                StatusText = "Computing trade volumes...";
                volumeByType = await Task.Run(() =>
                    _marketHistoryRepository.GetAverageDailyVolumeAsync(
                        destRegionId.Value, topCandidateTypes, days: 30));
            }

            StatusText = "Computing optimal trades...";

            // Phase 3: Recompute candidates with volume caps
            var candidates = new List<TradeAdvisorResult>();

            foreach (var raw in rawCandidates)
            {
                var avgDailyVol = volumeByType.GetValueOrDefault(raw.TypeId, 0);

                // Skip items with no trade history (dead market)
                if (volumeByType.Count > 0 && avgDailyVol < 1)
                    continue;

                // Cap units to ~7 days of sales based on real volume
                var units = raw.Units;
                if (avgDailyVol >= 1)
                {
                    var maxByVolume = (int)Math.Ceiling(avgDailyVol * 7);
                    units = Math.Min(units, maxByVolume);
                }
                if (units <= 0) continue;

                // Compute exact costs at this unit count
                var totalBuyCost = raw.BuyPricePerUnit * units;
                var grossRevenue = raw.SellPricePerUnit * units;

                double transportCost = 0;
                TransportRateType? rateType = null;
                if (SelectedHaulingRoute is not null)
                {
                    var result = HaulingRoute.CalculateTotalTransportCost(
                        SelectedHaulingRoute, raw.VolumePerUnit, units);
                    transportCost = result.Cost;
                    rateType = result.RateType;
                }

                var brokerFee = grossRevenue * brokerPct;
                var salesTax = grossRevenue * taxPct;
                var totalCost = totalBuyCost + transportCost + brokerFee + salesTax;

                // Trim units down if exact total cost exceeds budget
                while (units > 0 && totalCost > maxBudget)
                {
                    units--;
                    totalBuyCost = raw.BuyPricePerUnit * units;
                    grossRevenue = raw.SellPricePerUnit * units;
                    if (SelectedHaulingRoute is not null)
                    {
                        var r = HaulingRoute.CalculateTotalTransportCost(
                            SelectedHaulingRoute, raw.VolumePerUnit, units);
                        transportCost = r.Cost;
                        rateType = r.RateType;
                    }
                    brokerFee = grossRevenue * brokerPct;
                    salesTax = grossRevenue * taxPct;
                    totalCost = totalBuyCost + transportCost + brokerFee + salesTax;
                }
                if (units <= 0) continue;

                var netProfit = grossRevenue - totalCost;
                if (netProfit <= 0) continue;

                var cargoM3 = raw.VolumePerUnit * units;
                var iskPerM3 = cargoM3 > 0 ? netProfit / cargoM3 : 0;
                var roiPct = totalCost > 0 ? netProfit / totalCost * 100.0 : 0;
                double? daysToSell = avgDailyVol >= 1 ? (double)units / avgDailyVol : null;
                double? iskPerDay = daysToSell is > 0 ? netProfit / daysToSell.Value : null;

                candidates.Add(new TradeAdvisorResult
                {
                    TypeId = raw.TypeId,
                    TypeName = raw.TypeName,
                    Category = raw.Category,
                    IconUrl = raw.IconUrl,
                    VolumePerUnit = raw.VolumePerUnit,
                    Units = units,
                    BuyPricePerUnit = raw.BuyPricePerUnit,
                    SellPricePerUnit = raw.SellPricePerUnit,
                    TotalBuyCost = totalBuyCost,
                    TransportCost = transportCost,
                    TransportRateLabel = FormatRateType(rateType),
                    BrokerFee = brokerFee,
                    SalesTax = salesTax,
                    TotalCost = totalCost,
                    GrossRevenue = grossRevenue,
                    NetProfit = netProfit,
                    RoiPercent = roiPct,
                    CargoM3 = cargoM3,
                    IskPerM3 = iskPerM3,
                    DaysToSell = daysToSell,
                    IskPerDay = iskPerDay,
                    SourceAvailable = raw.SourceAvailable,
                    DestAvailable = raw.DestAvailable,
                    AvgDailyVolume = avgDailyVol
                });
            }

            if (IsSingleItemMode)
            {
                ApplySingleItemMode(candidates, resultCount);
            }
            else
            {
                ApplyFillCargoMode(candidates, maxBudget, cargoCapacity, brokerPct, taxPct);
            }

            var view = new DataGridCollectionView(Results);
            view.Filter = FilterRow;
            ResultsView = view;

            StatusText = $"{Results.Count} trades found \u2014 {DateTime.Now:HH:mm:ss}";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Analysis failed: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void ApplySingleItemMode(List<TradeAdvisorResult> candidates, int resultCount)
    {
        var sorted = SelectedRankBy.Value switch
        {
            "Roi" => candidates.OrderByDescending(c => c.RoiPercent),
            "IskPerM3" => candidates.OrderByDescending(c => c.IskPerM3),
            "IskPerDay" => candidates.OrderByDescending(c => c.IskPerDay ?? 0),
            _ => candidates.OrderByDescending(c => c.NetProfit)
        };

        var rank = 1;
        foreach (var item in sorted.Take(resultCount))
        {
            item.Rank = rank++;
            Results.Add(item);
        }

        ShowManifestSummary = false;
    }

    private void ApplyFillCargoMode(
        List<TradeAdvisorResult> candidates,
        double maxBudget,
        double cargoCapacity,
        double brokerPct,
        double taxPct)
    {
        // Greedy knapsack by ISK/m3
        var sorted = candidates.OrderByDescending(c => c.IskPerM3).ToList();
        var remainingBudget = maxBudget;
        var remainingCargo = cargoCapacity;
        var manifest = new List<TradeAdvisorResult>();

        foreach (var item in sorted)
        {
            if (remainingCargo < 0.01 || remainingBudget < 1) break;

            // Estimate per-unit total cost to respect remaining budget
            var transportPerUnit = SelectedHaulingRoute is not null
                ? HaulingRoute.CalculatePerUnitCost(SelectedHaulingRoute, item.VolumePerUnit)
                : 0.0;
            var feesPctPerUnit = item.SellPricePerUnit * (brokerPct + taxPct);
            var costPerUnit = item.BuyPricePerUnit + transportPerUnit + feesPctPerUnit;

            var maxByBudget = costPerUnit > 0 ? (int)Math.Floor(remainingBudget / costPerUnit) : int.MaxValue;
            var maxByCargo = (int)Math.Floor(remainingCargo / item.VolumePerUnit);
            // Units already capped by volume in phase 3, use item.Units as the volume-aware max
            var units = Math.Min(maxByBudget, Math.Min(maxByCargo, item.Units));
            if (units <= 0) continue;

            // Compute exact costs for actual units
            var totalBuyCost = item.BuyPricePerUnit * units;
            var grossRevenue = item.SellPricePerUnit * units;

            double transportCost = 0;
            TransportRateType? rateType = null;
            if (SelectedHaulingRoute is not null)
            {
                var result = HaulingRoute.CalculateTotalTransportCost(
                    SelectedHaulingRoute, item.VolumePerUnit, units);
                transportCost = result.Cost;
                rateType = result.RateType;
            }

            var brokerFee = grossRevenue * brokerPct;
            var salesTax = grossRevenue * taxPct;
            var totalCost = totalBuyCost + transportCost + brokerFee + salesTax;

            // Trim units if exact total cost exceeds remaining budget
            while (units > 0 && totalCost > remainingBudget)
            {
                units--;
                totalBuyCost = item.BuyPricePerUnit * units;
                grossRevenue = item.SellPricePerUnit * units;
                if (SelectedHaulingRoute is not null)
                {
                    var r = HaulingRoute.CalculateTotalTransportCost(
                        SelectedHaulingRoute, item.VolumePerUnit, units);
                    transportCost = r.Cost;
                    rateType = r.RateType;
                }
                brokerFee = grossRevenue * brokerPct;
                salesTax = grossRevenue * taxPct;
                totalCost = totalBuyCost + transportCost + brokerFee + salesTax;
            }
            if (units <= 0) continue;

            var netProfit = grossRevenue - totalCost;
            if (netProfit <= 0) continue;

            var cargoM3 = item.VolumePerUnit * units;
            var iskPerM3 = cargoM3 > 0 ? netProfit / cargoM3 : 0;
            var roiPct = totalCost > 0 ? netProfit / totalCost * 100.0 : 0;
            var avgDailyVol = item.AvgDailyVolume;
            double? daysToSell = avgDailyVol >= 1 ? (double)units / avgDailyVol : null;
            double? iskPerDay = daysToSell is > 0 ? netProfit / daysToSell.Value : null;

            manifest.Add(new TradeAdvisorResult
            {
                TypeId = item.TypeId,
                TypeName = item.TypeName,
                Category = item.Category,
                IconUrl = item.IconUrl,
                VolumePerUnit = item.VolumePerUnit,
                Units = units,
                BuyPricePerUnit = item.BuyPricePerUnit,
                SellPricePerUnit = item.SellPricePerUnit,
                TotalBuyCost = totalBuyCost,
                TransportCost = transportCost,
                TransportRateLabel = FormatRateType(rateType),
                BrokerFee = brokerFee,
                SalesTax = salesTax,
                TotalCost = totalCost,
                GrossRevenue = grossRevenue,
                NetProfit = netProfit,
                RoiPercent = roiPct,
                CargoM3 = cargoM3,
                IskPerM3 = iskPerM3,
                DaysToSell = daysToSell,
                IskPerDay = iskPerDay,
                SourceAvailable = item.SourceAvailable,
                DestAvailable = item.DestAvailable,
                AvgDailyVolume = avgDailyVol
            });

            remainingBudget -= totalCost;
            remainingCargo -= cargoM3;
        }

        var rank = 1;
        foreach (var item in manifest)
        {
            item.Rank = rank++;
            Results.Add(item);
        }

        // Compute manifest summary
        if (manifest.Count > 0)
        {
            var totalCargoUsed = manifest.Sum(m => m.CargoM3);
            var totalCostUsed = manifest.Sum(m => m.TotalCost);
            var totalProfit = manifest.Sum(m => m.NetProfit);
            var roi = totalCostUsed > 0 ? totalProfit / totalCostUsed * 100.0 : 0;

            ManifestItemCount = $"{manifest.Count} items";
            ManifestCargoUsed = cargoCapacity < double.MaxValue
                ? $"{totalCargoUsed:N0} / {cargoCapacity:N0} m\u00b3 ({totalCargoUsed / cargoCapacity * 100:N1}%)"
                : $"{totalCargoUsed:N0} m\u00b3";
            ManifestBudgetUsed = maxBudget < double.MaxValue
                ? $"{totalCostUsed:N0} / {maxBudget:N0} ISK"
                : $"{totalCostUsed:N0} ISK";
            ManifestTotalProfit = $"{totalProfit:N0} ISK";
            ManifestRoi = $"{roi:N1}%";
            ShowManifestSummary = true;
        }
        else
        {
            ShowManifestSummary = false;
        }
    }

    private static string? FormatRateType(TransportRateType? rateType) => rateType switch
    {
        TransportRateType.Minimum => "minimum",
        TransportRateType.FullLoad => "full load",
        TransportRateType.PerM3 => "per m\u00b3",
        _ => null
    };

    private bool FilterRow(object obj)
    {
        if (string.IsNullOrWhiteSpace(SearchText))
            return true;

        if (obj is not TradeAdvisorResult result)
            return false;

        var tokens = SearchText.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        foreach (var token in tokens)
        {
            if (!SearchHelpers.FuzzyMatch(result.TypeName, token) &&
                !SearchHelpers.FuzzyMatch(result.Category, token))
            {
                return false;
            }
        }

        return true;
    }

    // Context menu commands

    [RelayCommand]
    private async Task CopyRow(TradeAdvisorResult? row)
    {
        if (row is null || _clipboardService is null) return;
        await _clipboardService.CopyRowAsync(FormatResultRow(row));
    }

    [RelayCommand]
    private async Task CopyAllResults()
    {
        if (_clipboardService is null) return;
        await _clipboardService.CopyGridAsync(Results.Select(FormatResultRow));
    }

    private static IEnumerable<(string header, string value)> FormatResultRow(TradeAdvisorResult r) =>
    [
        ("#", r.Rank.ToString()),
        ("Item", r.TypeName),
        ("Units", r.Units.ToString("N0")),
        ("Buy Cost", r.TotalBuyCost.ToString("N0")),
        ("Revenue", r.GrossRevenue.ToString("N0")),
        ("Transport", r.TransportCost.ToString("N0")),
        ("Broker Fee", r.BrokerFee.ToString("N0")),
        ("Sales Tax", r.SalesTax.ToString("N0")),
        ("Total Cost", r.TotalCost.ToString("N0")),
        ("Profit", r.NetProfit.ToString("N0")),
        ("ROI %", r.RoiPercent.ToString("N1")),
        ("Cargo m\u00b3", r.CargoM3.ToString("N0")),
        ("ISK/m\u00b3", r.IskPerM3.ToString("N0")),
        ("Avg Vol", r.AvgDailyVolume.ToString("N0")),
        ("Days", r.DaysToSell?.ToString("N1") ?? ""),
        ("ISK/Day", r.IskPerDay?.ToString("N0") ?? ""),
    ];

    [RelayCommand]
    private async Task OpenMarketInGame(TradeAdvisorResult? row)
    {
        if (row is null || _esi is null) return;
        await _esi.Ui.OpenMarketDetailsAsync((int)row.TypeId);
    }

    [RelayCommand]
    private void AddToWatchlist(TradeAdvisorResult? row)
    {
        if (row is null || _watchlistService is null) return;
        _watchlistService.Add(row.TypeId, row.TypeName);
    }

    [RelayCommand]
    private void ClearSearch()
    {
        SearchText = null;
    }

    private static double? TryParseDouble(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        // Remove thousands separators before parsing
        var cleaned = text.Replace(",", "").Replace(" ", "");
        return double.TryParse(cleaned, CultureInfo.InvariantCulture, out var v) ? v : null;
    }
}
