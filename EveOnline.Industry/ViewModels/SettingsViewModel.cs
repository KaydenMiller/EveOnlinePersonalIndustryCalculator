using System.Collections.Generic;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EveOnline.Core.Ids;
using EveOnline.Industry.Services;

namespace EveOnline.Industry.ViewModels;

public partial class SettingsViewModel : ViewModelBase
{
    private readonly StructureSettingsService _structureSettings;
    private readonly ThemeService _themeService;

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

    public ObservableCollection<KnownStructure> Structures => _structureSettings.Structures;
    public IReadOnlyList<FactionTheme> AvailableThemes => ThemeService.Themes;

    public SettingsViewModel(StructureSettingsService structureSettings, ThemeService themeService)
    {
        _structureSettings = structureSettings;
        _themeService = themeService;
        _selectedTheme = themeService.SelectedTheme;
        _defaultStructure = structureSettings.DefaultStructure;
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
}
