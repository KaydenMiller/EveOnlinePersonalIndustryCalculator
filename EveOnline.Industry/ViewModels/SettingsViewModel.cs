using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EveOnline.Core.Ids;
using EveOnline.Esi.Client;
using EveOnline.Industry.Helpers;
using EveOnline.Industry.Services;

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

    // Display preferences
    [ObservableProperty]
    private bool _useAccountingNegatives;

    [ObservableProperty]
    private string _selectedColorPalette = "None";

    public static IReadOnlyList<string> ColorPaletteOptions { get; } =
        ["None", "Green / Red", "Blue / Orange (colorblind-safe)", "Teal / Magenta (colorblind-safe)"];

    public ObservableCollection<StructureSearchResult> SearchResults { get; } = new();

    public bool CanSearch => _esi is not null && _characterId is not null;
    public bool HasSdeService => _sdeUpdateService is not null;

    public ObservableCollection<KnownStructure> Structures => _structureSettings.Structures;
    public IReadOnlyList<FactionTheme> AvailableThemes => ThemeService.Themes;

    public SettingsViewModel(StructureSettingsService structureSettings, ThemeService themeService, UserPreferencesService preferencesService, SdeUpdateService? sdeUpdateService = null)
    {
        _structureSettings = structureSettings;
        _themeService = themeService;
        _preferencesService = preferencesService;
        _sdeUpdateService = sdeUpdateService;
        _selectedTheme = themeService.SelectedTheme;
        _defaultStructure = structureSettings.DefaultStructure;
        _useAccountingNegatives = preferencesService.Preferences.UseAccountingNegatives;
        _selectedColorPalette = preferencesService.Preferences.NegativeColorPalette;
    }

    public SettingsViewModel(StructureSettingsService structureSettings, ThemeService themeService, UserPreferencesService preferencesService, EsiClient esi, CharacterId characterId, SdeUpdateService? sdeUpdateService = null)
        : this(structureSettings, themeService, preferencesService, sdeUpdateService)
    {
        _esi = esi;
        _characterId = characterId;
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
    private void AddFromSearch()
    {
        if (SelectedSearchResult is null) return;

        var structureId = new StructureId(SelectedSearchResult.Id);
        _structureSettings.AddStructure(structureId, SelectedSearchResult.Name);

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
}
