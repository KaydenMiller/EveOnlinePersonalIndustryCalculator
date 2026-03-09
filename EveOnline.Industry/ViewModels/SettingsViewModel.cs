using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EveOnline.Core.Ids;
using EveOnline.Esi.Client;
using EveOnline.Industry.Services;

namespace EveOnline.Industry.ViewModels;

public record StructureSearchResult(long Id, string Name);

public partial class SettingsViewModel : ViewModelBase
{
    private readonly StructureSettingsService _structureSettings;
    private readonly ThemeService _themeService;
    private readonly EsiClient? _esi;
    private readonly CharacterId? _characterId;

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

    public ObservableCollection<StructureSearchResult> SearchResults { get; } = new();

    public bool CanSearch => _esi is not null && _characterId is not null;

    public ObservableCollection<KnownStructure> Structures => _structureSettings.Structures;
    public IReadOnlyList<FactionTheme> AvailableThemes => ThemeService.Themes;

    public SettingsViewModel(StructureSettingsService structureSettings, ThemeService themeService)
    {
        _structureSettings = structureSettings;
        _themeService = themeService;
        _selectedTheme = themeService.SelectedTheme;
        _defaultStructure = structureSettings.DefaultStructure;
    }

    public SettingsViewModel(StructureSettingsService structureSettings, ThemeService themeService, EsiClient esi, CharacterId characterId)
        : this(structureSettings, themeService)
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

        if (!StructureId.TryParse(NewStructureId, null, out var structureId))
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

            if (!RegionId.TryParse(NewRegionId, null, out var regionId))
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
}
