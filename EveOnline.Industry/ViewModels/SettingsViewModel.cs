using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EveOnline.Core.Ids;
using EveOnline.Industry.Services;

namespace EveOnline.Industry.ViewModels;

public partial class SettingsViewModel : ViewModelBase
{
    private readonly StructureSettingsService _structureSettings;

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

    public ObservableCollection<KnownStructure> Structures => _structureSettings.Structures;

    public SettingsViewModel(StructureSettingsService structureSettings)
    {
        _structureSettings = structureSettings;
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
            _structureSettings.RemoveStructure(SelectedStructure);
            SelectedStructure = null;
        }
    }
}
