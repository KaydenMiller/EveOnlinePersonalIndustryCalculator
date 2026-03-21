using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using EveOnline.Industry.ViewModels;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace EveOnline.Industry.Services;

public class UserPreferences
{
    // Theme
    public string SelectedThemeName { get; set; } = "Default";

    // Column visibility (StructureOrdersView)
    public bool ShowIconColumn { get; set; } = true;
    public bool ShowCategoryColumn { get; set; } = true;
    public bool ShowItemColumn { get; set; } = true;
    public bool ShowBuyColumn { get; set; } = true;
    public bool ShowPriceColumn { get; set; } = true;
    public bool ShowRemainColumn { get; set; } = true;
    public bool ShowTotalColumn { get; set; } = true;
    public bool ShowRangeColumn { get; set; } = true;
    public bool ShowIssuedColumn { get; set; } = true;
    public bool ShowDaysColumn { get; set; } = true;

    // Known structures
    public List<SavedStructure> Structures { get; set; } = [];
    public long? DefaultStructureId { get; set; }

    // Structure orders filters
    public StructureOrdersFilterSettings OrdersFilters { get; set; } = new();

    // Market comparison
    public MarketComparisonFilterSettings ComparisonFilters { get; set; } = new();
    public MarketComparisonSortSettings ComparisonSort { get; set; } = new();
    public List<long> ExcludedTypeIds { get; set; } = [];

    // Hauling routes
    public List<SavedHaulingRoute> HaulingRoutes { get; set; } = [];
    public string? SelectedHaulingRouteId { get; set; }

    // SDE update tracking
    public string? SdeMd5Hash { get; set; }

    // Display formatting
    public bool UseAccountingNegatives { get; set; }
    public string NegativeColorPalette { get; set; } = "None";

    // Comparison column visibility
    public bool ShowCompIconColumn { get; set; } = true;
    public bool ShowCompCategoryColumn { get; set; } = true;
    public bool ShowCompItemColumn { get; set; } = true;
    public bool ShowCompSourceSellColumn { get; set; } = true;
    public bool ShowCompSourceBuyColumn { get; set; } = true;
    public bool ShowCompSourceVolumeColumn { get; set; } = true;
    public bool ShowCompDestSellColumn { get; set; } = true;
    public bool ShowCompDestBuyColumn { get; set; } = true;
    public bool ShowCompDestVolumeColumn { get; set; } = true;
    public bool ShowCompVolumeM3Column { get; set; } = true;
    public bool ShowCompMarginColumn { get; set; } = true;
    public bool ShowCompMarginPctColumn { get; set; } = true;
    public bool ShowCompRoundedColumn { get; set; }

    // Hauling columns in comparison view
    public bool ShowCompTransportCostColumn { get; set; } = true;
    public bool ShowCompNetMarginColumn { get; set; } = true;
    public bool ShowCompNetMarginPctColumn { get; set; } = true;
    public bool ShowCompSourceMdsColumn { get; set; }
    public bool ShowCompDestMdsColumn { get; set; }

    // MDS daily consumption
    public int? MdsDailyConsumption { get; set; }

    // Remember last comparison pair (Phase 2F)
    public long? LastCompareSourceId { get; set; }
    public long? LastCompareDestId { get; set; }

    // Column presets (Phase 3A)
    public string? ActiveColumnPreset { get; set; }

    // Comparison history (Phase 3B)
    public List<ComparisonHistoryEntry> ComparisonHistory { get; set; } = [];

    // Watchlist (Phase 3C)
    public List<WatchedItem> WatchedItems { get; set; } = [];

    // Trading fees (Phase 3D)
    public double DefaultBrokerFeePercent { get; set; } = 2.5;
    public double DefaultSalesTaxPercent { get; set; } = 3.6;

    // Search history (Phase 3E)
    public List<string> RecentSearches { get; set; } = [];

    // Persisted DataGrid column widths (outer key = grid key, inner key = column header)
    public Dictionary<string, Dictionary<string, double>> ColumnWidths { get; set; } = new();

    // Persisted DataGrid column order (key = grid key, value = column keys in display order)
    public Dictionary<string, List<string>> ColumnOrder { get; set; } = new();

    // View state persistence (Session vs Persistent)
    public bool PersistViewSelections { get; set; }

    // Price History last selection (persisted when PersistViewSelections is true)
    public long? LastPriceHistoryTypeId { get; set; }
    public string? LastPriceHistoryTypeName { get; set; }
    public long? LastPriceHistoryStructureId { get; set; }
    public int? LastPriceHistoryDays { get; set; }
    public bool? LastPriceHistoryShowVolume { get; set; }

    // Trade Advisor
    public TradeAdvisorSettings TradeAdvisor { get; set; } = new();

    // Multi-character (Phase A)
    public long? LastPrimaryCharacterId { get; set; }

    // OpenTelemetry collector export
    public OtlpSettings Otlp { get; set; } = new();
}

public class OtlpSettings
{
    /// <summary>Master on/off for OTLP export. File-based export always runs regardless.</summary>
    public bool TelemetryEnabled { get; set; } = false;

    /// <summary>gRPC endpoint, e.g. http://localhost:4317</summary>
    public string? GrpcEndpoint { get; set; }

    /// <summary>HTTP/protobuf endpoint, e.g. http://localhost:4318</summary>
    public string? HttpEndpoint { get; set; }

    public bool ExportTraces { get; set; } = true;
    public bool ExportMetrics { get; set; } = true;
    public bool ExportLogs { get; set; } = true;
}

public class ComparisonHistoryEntry
{
    public long SourceId { get; set; }
    public string SourceName { get; set; } = "";
    public long DestId { get; set; }
    public string DestName { get; set; } = "";
    public string Timestamp { get; set; } = "";
    public int ResultCount { get; set; }
    public string? TopMarginItem { get; set; }
}

public class WatchedItem
{
    public long TypeId { get; set; }
    public string TypeName { get; set; } = "";
    public string AddedAt { get; set; } = "";
}

public class SavedStructure
{
    public long StructureId { get; set; }
    public string Name { get; set; } = "";
    public string LocationType { get; set; } = "PlayerStructure";
    public long RegionId { get; set; }
    public string SourceComparePrice { get; set; } = "LowestSell";
    public string DestComparePrice { get; set; } = "LowestSell";
}

public class SavedHaulingRoute
{
    public string Id { get; set; } = "";
    public string PickupName { get; set; } = "";
    public string DropoffName { get; set; } = "";
    public double MinimumRate { get; set; }
    public double PerM3Rate { get; set; }
    public double? FullLoadRate { get; set; }
    public double? FullLoadCapacityM3 { get; set; }
}

public class TradeAdvisorSettings
{
    public double? MaxBudget { get; set; }
    public int ResultCount { get; set; } = 10;
    public string RankBy { get; set; } = "NetProfit";
    public string Mode { get; set; } = "SingleItem";
}

public class UserPreferencesService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _filePath;

    public UserPreferences Preferences { get; }

    private ILogger<UserPreferencesService> _logger = NullLogger<UserPreferencesService>.Instance;

    // Called after DI is built so the real MEL logger (routed to OTLP) is used for all post-startup log calls.
    internal void SetLogger(ILogger<UserPreferencesService> logger) => _logger = logger;

    public UserPreferencesService()
    {
        _filePath = Path.Combine(AppContext.BaseDirectory, "preferences.json");
        Preferences = Load();
    }

    public void Save()
    {
        try
        {
            var json = JsonSerializer.Serialize(Preferences, JsonOptions);
            File.WriteAllText(_filePath, json);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to save preferences to {Path}", _filePath);
        }
    }

    private UserPreferences Load()
    {
        try
        {
            if (File.Exists(_filePath))
            {
                var json = File.ReadAllText(_filePath);
                return JsonSerializer.Deserialize<UserPreferences>(json) ?? new UserPreferences();
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to load preferences from {Path}, using defaults", _filePath);
        }

        return new UserPreferences();
    }
}
