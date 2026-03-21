using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EveOnline.Core.Ids;
using EveOnline.Esi.Client;
using EveOnline.Industry.Domain.Repositories;
using EveOnline.Industry.Helpers;
using EveOnline.Industry.Services;
using EveOnline.Industry.StaticData.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace EveOnline.Industry.ViewModels;

public record StructureSearchResult(long Id, string Name);

public partial class SettingsViewModel : ViewModelBase
{
    private readonly StructureSettingsService _structureSettings;
    private readonly ThemeService _themeService;
    private readonly UserPreferencesService _preferencesService;
    private readonly EsiClient? _esi;
    private readonly CharacterId? _characterId;
    private readonly SdeUpdateService? _sdeUpdateService;
    private readonly EveOnlineDbContext? _sdeDb;
    private readonly IStructureMarketRepository? _marketRepository;
    private CancellationTokenSource? _sdeCts;
    private string? _pendingRemoteMd5;

    [ObservableProperty]
    private string _newStructureId = "";

    [ObservableProperty]
    private string _newStructureName = "";

    [ObservableProperty]
    private string _newRegionId = "";

    [ObservableProperty]
    private bool _isNpcStation;

    [ObservableProperty]
    private string? _validationMessage;

    [ObservableProperty]
    private KnownStructure? _selectedStructure;

    [ObservableProperty]
    private FactionTheme _selectedTheme;

    [ObservableProperty]
    private KnownStructure? _defaultStructure;

    [ObservableProperty]
    private string _searchText = "";

    [ObservableProperty]
    private bool _isSearching;

    [ObservableProperty]
    private string? _searchMessage;

    [ObservableProperty]
    private StructureSearchResult? _selectedSearchResult;

    // SDE update state
    [ObservableProperty]
    private bool _isCheckingSde;

    [ObservableProperty]
    private string? _sdeStatusMessage;

    [ObservableProperty]
    private double _sdeProgress;

    [ObservableProperty]
    private bool _sdeUpdateAvailable;

    [ObservableProperty]
    private bool _showSdeProgress;

    // View state persistence
    [ObservableProperty]
    private bool _persistViewSelections;

    // Display preferences
    [ObservableProperty]
    private bool _useAccountingNegatives;

    [ObservableProperty]
    private string _selectedColorPalette = "None";

    // Trading fees (Phase 3D)
    [ObservableProperty]
    private string _brokerFeeText = "2.5";

    [ObservableProperty]
    private string _salesTaxText = "3.6";

    // OpenTelemetry settings
    [ObservableProperty]
    private bool _otlpTelemetryEnabled;

    [ObservableProperty]
    private string _otlpGrpcEndpoint = "";

    [ObservableProperty]
    private string _otlpHttpEndpoint = "";

    [ObservableProperty]
    private bool _otlpExportTraces;

    [ObservableProperty]
    private bool _otlpExportMetrics;

    [ObservableProperty]
    private bool _otlpExportLogs;

    [ObservableProperty]
    private string? _otlpStatusMessage;

    // Repair volumes (DEBUG only)
    [ObservableProperty]
    private string? _repairStatusMessage;

    // Excluded items (Phase 2D)
    [ObservableProperty]
    private ExcludedItemDisplay? _selectedExcludedItem;

    public static IReadOnlyList<string> ColorPaletteOptions { get; } =
        ["None", "Green / Red", "Blue / Orange (colorblind-safe)", "Teal / Magenta (colorblind-safe)"];

    public ObservableCollection<StructureSearchResult> SearchResults { get; } = new();
    public ObservableCollection<ExcludedItemDisplay> ExcludedItems { get; } = new();

    public bool CanSearch => _esi is not null && _characterId is not null;
    public bool HasSdeService => _sdeUpdateService is not null;
    public int ExcludedCount => ExcludedItems.Count;

#if DEBUG
    public bool IsDebugBuild => true;
#else
    public bool IsDebugBuild => false;
#endif

    public ObservableCollection<KnownStructure> Structures => _structureSettings.Structures;
    public IReadOnlyList<FactionTheme> AvailableThemes => ThemeService.Themes;
    public static IReadOnlyList<PriceCompareType> PriceCompareTypes { get; } =
        [PriceCompareType.LowestSell, PriceCompareType.HighestSell, PriceCompareType.LowestBuy, PriceCompareType.HighestBuy];

    public SettingsViewModel(StructureSettingsService structureSettings, ThemeService themeService, UserPreferencesService preferencesService, SdeUpdateService? sdeUpdateService = null, EveOnlineDbContext? sdeDb = null, IStructureMarketRepository? marketRepository = null)
    {
        _structureSettings = structureSettings;
        _themeService = themeService;
        _preferencesService = preferencesService;
        _sdeUpdateService = sdeUpdateService;
        _sdeDb = sdeDb;
        _marketRepository = marketRepository;
        _selectedTheme = themeService.SelectedTheme;
        _defaultStructure = structureSettings.DefaultStructure;
        _persistViewSelections = preferencesService.Preferences.PersistViewSelections;
        _useAccountingNegatives = preferencesService.Preferences.UseAccountingNegatives;
        _selectedColorPalette = preferencesService.Preferences.NegativeColorPalette;
        _brokerFeeText = preferencesService.Preferences.DefaultBrokerFeePercent.ToString(CultureInfo.InvariantCulture);
        _salesTaxText = preferencesService.Preferences.DefaultSalesTaxPercent.ToString(CultureInfo.InvariantCulture);

        var otlp = preferencesService.Preferences.Otlp;
        _otlpTelemetryEnabled = otlp.TelemetryEnabled;
        _otlpGrpcEndpoint = otlp.GrpcEndpoint ?? "";
        _otlpHttpEndpoint = otlp.HttpEndpoint ?? "";
        _otlpExportTraces = otlp.ExportTraces;
        _otlpExportMetrics = otlp.ExportMetrics;
        _otlpExportLogs = otlp.ExportLogs;

        LoadExcludedItems();
    }

    public SettingsViewModel(StructureSettingsService structureSettings, ThemeService themeService, UserPreferencesService preferencesService, EsiClient esi, CharacterId characterId, SdeUpdateService? sdeUpdateService = null, EveOnlineDbContext? sdeDb = null, IStructureMarketRepository? marketRepository = null)
        : this(structureSettings, themeService, preferencesService, sdeUpdateService, sdeDb, marketRepository)
    {
        _esi = esi;
        _characterId = characterId;
    }

    partial void OnPersistViewSelectionsChanged(bool value)
    {
        _preferencesService.Preferences.PersistViewSelections = value;
        _preferencesService.Save();
    }

    partial void OnSelectedThemeChanged(FactionTheme value)
    {
        _themeService.SelectedTheme = value;
    }

    partial void OnDefaultStructureChanged(KnownStructure? value)
    {
        _structureSettings.SetDefaultStructure(value);
    }

    partial void OnUseAccountingNegativesChanged(bool value)
    {
        IskConverter.UseAccountingNegatives = value;
        _preferencesService.Preferences.UseAccountingNegatives = value;
        _preferencesService.Save();
    }

    partial void OnSelectedColorPaletteChanged(string value)
    {
        ApplyColorPalette(value);
        _preferencesService.Preferences.NegativeColorPalette = value;
        _preferencesService.Save();
    }

    public static void ApplyColorPalette(string palette)
    {
        switch (palette)
        {
            case "Green / Red":
                IskBrushConverter.PositiveBrush = SolidColorBrush.Parse("#4CAF50");
                IskBrushConverter.NegativeBrush = SolidColorBrush.Parse("#EF5350");
                break;
            case "Blue / Orange (colorblind-safe)":
                IskBrushConverter.PositiveBrush = SolidColorBrush.Parse("#4DA6FF");
                IskBrushConverter.NegativeBrush = SolidColorBrush.Parse("#FF8C42");
                break;
            case "Teal / Magenta (colorblind-safe)":
                IskBrushConverter.PositiveBrush = SolidColorBrush.Parse("#26C6DA");
                IskBrushConverter.NegativeBrush = SolidColorBrush.Parse("#EC407A");
                break;
            default:
                IskBrushConverter.PositiveBrush = null;
                IskBrushConverter.NegativeBrush = null;
                break;
        }
    }

    [RelayCommand]
    private void AddStructure()
    {
        ValidationMessage = null;

        if (string.IsNullOrWhiteSpace(NewStructureId))
        {
            ValidationMessage = "Structure ID is required.";
            return;
        }

        if (string.IsNullOrWhiteSpace(NewStructureName))
        {
            ValidationMessage = "Structure name is required.";
            return;
        }

        if (!StructureId.TryParse(NewStructureId.Replace(",", ""), null, out var structureId))
        {
            ValidationMessage = "Invalid Structure ID. Must be a positive number.";
            return;
        }

        if (IsNpcStation)
        {
            if (string.IsNullOrWhiteSpace(NewRegionId))
            {
                ValidationMessage = "Region ID is required for NPC stations.";
                return;
            }

            if (!RegionId.TryParse(NewRegionId.Replace(",", ""), null, out var regionId))
            {
                ValidationMessage = "Invalid Region ID. Must be between 10000000 and 19999999.";
                return;
            }

            _structureSettings.AddStructure(structureId, NewStructureName.Trim(), regionId);
        }
        else
        {
            _structureSettings.AddStructure(structureId, NewStructureName.Trim());
        }

        NewStructureId = "";
        NewStructureName = "";
        NewRegionId = "";
        IsNpcStation = false;
    }

    [RelayCommand]
    private void RemoveStructure()
    {
        if (SelectedStructure is not null)
        {
            if (DefaultStructure == SelectedStructure)
            {
                DefaultStructure = null;
            }
            _structureSettings.RemoveStructure(SelectedStructure);
            SelectedStructure = null;
        }
    }

    [RelayCommand]
    private void ResetStructures()
    {
        _structureSettings.ResetToDefaults();
        DefaultStructure = _structureSettings.DefaultStructure;
        SelectedStructure = null;
    }

    [RelayCommand]
    private async Task SearchStructures()
    {
        if (_esi is null || _characterId is null) return;

        SearchMessage = null;
        SearchResults.Clear();
        SelectedSearchResult = null;

        if (SearchText.Trim().Length < 3)
        {
            SearchMessage = "Enter at least 3 characters to search.";
            return;
        }

        try
        {
            IsSearching = true;

            var structureIds = await _esi.Search.SearchStructuresAsync(_characterId.Value, SearchText.Trim());

            if (structureIds.Count == 0)
            {
                SearchMessage = "No structures found.";
                return;
            }

            foreach (var id in structureIds)
            {
                try
                {
                    var info = await _esi.Universe.GetStructureInfoAsync(new StructureId(id));
                    SearchResults.Add(new StructureSearchResult(id, info.Name));
                }
                catch
                {
                    SearchResults.Add(new StructureSearchResult(id, $"(Unknown — ID {id})"));
                }
            }
        }
        catch (Exception ex)
        {
            SearchMessage = $"Search failed: {ex.Message}";
        }
        finally
        {
            IsSearching = false;
        }
    }

    [RelayCommand]
    private async Task AddFromSearch()
    {
        if (SelectedSearchResult is null) return;

        var structureId = new StructureId(SelectedSearchResult.Id);
        var name = SelectedSearchResult.Name;

        // Try to resolve the region (structure info is cached from the search)
        RegionId? regionId = null;
        if (_esi is not null && _sdeDb is not null)
        {
            try
            {
                var info = await _esi.Universe.GetStructureInfoAsync(structureId);
                var systemId = (int)info.SolarSystemId;
                var system = await Task.Run(() =>
                    _sdeDb.MapSolarSystems.FirstOrDefault(s => s.SolarSystemId == systemId));
                if (system?.RegionId is not null)
                    regionId = new RegionId(system.RegionId.Value);
            }
            catch { /* Non-critical — add without region */ }
        }

        if (regionId is not null)
            _structureSettings.AddStructure(structureId, name, regionId.Value);
        else
            _structureSettings.AddStructure(structureId, name);

        SearchResults.Remove(SelectedSearchResult);
        SelectedSearchResult = null;
    }

    [RelayCommand]
    private async Task CheckSdeUpdate()
    {
        if (_sdeUpdateService is null) return;

        try
        {
            IsCheckingSde = true;
            SdeStatusMessage = "Checking for updates...";
            SdeUpdateAvailable = false;

            var result = await _sdeUpdateService.CheckForUpdateAsync();

            if (result.IsUpdateAvailable)
            {
                _pendingRemoteMd5 = result.RemoteMd5;
                SdeUpdateAvailable = true;
                SdeStatusMessage = "A new SDE version is available.";
            }
            else
            {
                SdeStatusMessage = "SDE is up to date.";
            }
        }
        catch (Exception ex)
        {
            SdeStatusMessage = $"Check failed: {ex.Message}";
        }
        finally
        {
            IsCheckingSde = false;
        }
    }

    [RelayCommand]
    private async Task ApplySdeUpdate()
    {
        if (_sdeUpdateService is null) return;

        _sdeCts?.Cancel();
        _sdeCts = new CancellationTokenSource();

        try
        {
            IsCheckingSde = true;
            ShowSdeProgress = true;
            SdeUpdateAvailable = false;
            SdeProgress = 0;

            var progress = new Progress<(double percent, string status)>(p =>
            {
                SdeProgress = p.percent;
                SdeStatusMessage = p.status;
            });

            await _sdeUpdateService.UpdateAsync(progress, _sdeCts.Token);

            ShowSdeProgress = false;
        }
        catch (OperationCanceledException)
        {
            SdeStatusMessage = "Update cancelled.";
        }
        catch (Exception ex)
        {
            SdeStatusMessage = $"Update failed: {ex.Message}";
        }
        finally
        {
            IsCheckingSde = false;
            ShowSdeProgress = false;
        }
    }

    // Trading fees (Phase 3D)
    partial void OnBrokerFeeTextChanged(string value)
    {
        if (double.TryParse(value, CultureInfo.InvariantCulture, out var pct))
        {
            _preferencesService.Preferences.DefaultBrokerFeePercent = pct;
            _preferencesService.Save();
        }
    }

    partial void OnSalesTaxTextChanged(string value)
    {
        if (double.TryParse(value, CultureInfo.InvariantCulture, out var pct))
        {
            _preferencesService.Preferences.DefaultSalesTaxPercent = pct;
            _preferencesService.Save();
        }
    }

    // OpenTelemetry settings
    partial void OnOtlpTelemetryEnabledChanged(bool value) => SaveOtlpSettings();
    partial void OnOtlpGrpcEndpointChanged(string value) => SaveOtlpSettings();
    partial void OnOtlpHttpEndpointChanged(string value) => SaveOtlpSettings();
    partial void OnOtlpExportTracesChanged(bool value) => SaveOtlpSettings();
    partial void OnOtlpExportMetricsChanged(bool value) => SaveOtlpSettings();
    partial void OnOtlpExportLogsChanged(bool value) => SaveOtlpSettings();

    private void SaveOtlpSettings()
    {
        var otlp = _preferencesService.Preferences.Otlp;
        otlp.TelemetryEnabled = OtlpTelemetryEnabled;
        otlp.GrpcEndpoint = string.IsNullOrWhiteSpace(OtlpGrpcEndpoint) ? null : OtlpGrpcEndpoint.Trim();
        otlp.HttpEndpoint = string.IsNullOrWhiteSpace(OtlpHttpEndpoint) ? null : OtlpHttpEndpoint.Trim();
        otlp.ExportTraces = OtlpExportTraces;
        otlp.ExportMetrics = OtlpExportMetrics;
        otlp.ExportLogs = OtlpExportLogs;
        _preferencesService.Save();
        OtlpStatusMessage = "Restart required to apply changes.";
    }

    // Repair volumes (DEBUG only)
    [RelayCommand]
    private async Task RepairVolumes()
    {
        if (_sdeDb is null || _marketRepository is null) return;

        try
        {
            RepairStatusMessage = "Repairing volumes...";

            var packagedVolumes = await _sdeDb.InvVolumes
                .AsNoTracking()
                .ToDictionaryAsync(v => v.TypeId, v => (double)v.Volume);

            var updated = 0;
            foreach (var (typeId, packagedVol) in packagedVolumes)
            {
                await _marketRepository.UpdateVolumeAsync(typeId, packagedVol);
                updated++;
            }

            RepairStatusMessage = $"Repaired {updated} type volumes (packaged).";
        }
        catch (Exception ex)
        {
            RepairStatusMessage = $"Repair failed: {ex.Message}";
        }
    }

    public void SaveStructureComparePrice()
    {
        _structureSettings.SaveStructureComparePrice();
    }

    // Excluded items management (Phase 2D)
    private void LoadExcludedItems()
    {
        ExcludedItems.Clear();
        foreach (var typeId in _preferencesService.Preferences.ExcludedTypeIds)
        {
            ExcludedItems.Add(new ExcludedItemDisplay(typeId, $"Type #{typeId}"));
        }
        OnPropertyChanged(nameof(ExcludedCount));
    }

    [RelayCommand]
    private void RemoveExcludedItem()
    {
        if (SelectedExcludedItem is null) return;

        _preferencesService.Preferences.ExcludedTypeIds.Remove(SelectedExcludedItem.TypeId);
        ExcludedItems.Remove(SelectedExcludedItem);
        SelectedExcludedItem = null;
        _preferencesService.Save();
        OnPropertyChanged(nameof(ExcludedCount));
    }

    [RelayCommand]
    private void ClearExcludedItems()
    {
        _preferencesService.Preferences.ExcludedTypeIds.Clear();
        ExcludedItems.Clear();
        SelectedExcludedItem = null;
        _preferencesService.Save();
        OnPropertyChanged(nameof(ExcludedCount));
    }
}

public record ExcludedItemDisplay(long TypeId, string DisplayName);
