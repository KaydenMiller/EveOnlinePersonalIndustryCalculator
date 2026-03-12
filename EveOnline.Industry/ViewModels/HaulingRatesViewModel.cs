using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EveOnline.Industry.Domain.ValueObjects;
using EveOnline.Industry.Services;

namespace EveOnline.Industry.ViewModels;

public partial class HaulingRatesViewModel : ViewModelBase
{
    private readonly HaulingRateService _haulingRateService;

    [ObservableProperty] private string? _pickupName;
    [ObservableProperty] private string? _dropoffName;
    [ObservableProperty] private string? _minimumRateText;
    [ObservableProperty] private string? _perM3RateText;
    [ObservableProperty] private string? _fullLoadRateText;
    [ObservableProperty] private string? _fullLoadCapacityText;
    [ObservableProperty] private string? _validationMessage;
    [ObservableProperty] private HaulingRoute? _selectedRoute;

    public ObservableCollection<HaulingRoute> Routes => _haulingRateService.Routes;

    public ObservableCollection<string> KnownLocationNames { get; } = new();

    public HaulingRatesViewModel(
        StructureSettingsService structureSettings,
        HaulingRateService haulingRateService)
    {
        _haulingRateService = haulingRateService;

        foreach (var structure in structureSettings.Structures)
        {
            KnownLocationNames.Add(structure.Name);
        }
    }

    [RelayCommand]
    private void AddRoute()
    {
        ValidationMessage = null;

        if (string.IsNullOrWhiteSpace(PickupName))
        {
            ValidationMessage = "Pickup location is required.";
            return;
        }

        if (string.IsNullOrWhiteSpace(DropoffName))
        {
            ValidationMessage = "Dropoff location is required.";
            return;
        }

        if (!double.TryParse(PerM3RateText?.Replace(",", ""), CultureInfo.InvariantCulture, out var perM3Rate) || perM3Rate <= 0)
        {
            ValidationMessage = "Per m\u00b3 rate is required and must be a positive number.";
            return;
        }

        double.TryParse(MinimumRateText?.Replace(",", ""), CultureInfo.InvariantCulture, out var minimumRate);

        double? fullLoadRate = double.TryParse(FullLoadRateText?.Replace(",", ""), CultureInfo.InvariantCulture, out var flr) ? flr : null;
        double? fullLoadCapacity = double.TryParse(FullLoadCapacityText?.Replace(",", ""), CultureInfo.InvariantCulture, out var flc) ? flc : null;

        _haulingRateService.AddRoute(PickupName.Trim(), DropoffName.Trim(),
            minimumRate, perM3Rate, fullLoadRate, fullLoadCapacity);

        // Clear form
        PickupName = null;
        DropoffName = null;
        MinimumRateText = null;
        PerM3RateText = null;
        FullLoadRateText = null;
        FullLoadCapacityText = null;
    }

    [RelayCommand]
    private void RemoveRoute()
    {
        if (SelectedRoute is not null)
        {
            _haulingRateService.RemoveRoute(SelectedRoute);
            SelectedRoute = null;
        }
    }

    [RelayCommand]
    private void SaveRoutes()
    {
        _haulingRateService.Save();
    }
}
