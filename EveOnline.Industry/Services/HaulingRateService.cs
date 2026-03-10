using System;
using System.Collections.ObjectModel;
using System.Linq;

namespace EveOnline.Industry.Services;

public class HaulingRoute
{
    public string Id { get; }
    public string PickupName { get; }
    public string DropoffName { get; }
    public double MinimumRate { get; }
    public double PerM3Rate { get; }
    public double? FullLoadRate { get; }
    public double? FullLoadCapacityM3 { get; }

    public string DisplayName => $"{PickupName} \u2192 {DropoffName}";

    public double? EffectiveFullLoadPerM3 =>
        FullLoadRate.HasValue && FullLoadCapacityM3 is > 0
            ? FullLoadRate.Value / FullLoadCapacityM3.Value
            : null;

    public HaulingRoute(string id, string pickupName, string dropoffName,
        double minimumRate, double perM3Rate,
        double? fullLoadRate, double? fullLoadCapacityM3)
    {
        Id = id;
        PickupName = pickupName;
        DropoffName = dropoffName;
        MinimumRate = minimumRate;
        PerM3Rate = perM3Rate;
        FullLoadRate = fullLoadRate;
        FullLoadCapacityM3 = fullLoadCapacityM3;
    }
}

public class HaulingRateService
{
    private readonly UserPreferencesService _preferencesService;

    public ObservableCollection<HaulingRoute> Routes { get; } = new();

    public HaulingRateService(UserPreferencesService preferencesService)
    {
        _preferencesService = preferencesService;

        foreach (var saved in preferencesService.Preferences.HaulingRoutes)
        {
            Routes.Add(new HaulingRoute(
                saved.Id, saved.PickupName, saved.DropoffName,
                saved.MinimumRate, saved.PerM3Rate,
                saved.FullLoadRate, saved.FullLoadCapacityM3));
        }
    }

    public void AddRoute(string pickupName, string dropoffName,
        double minimumRate, double perM3Rate,
        double? fullLoadRate, double? fullLoadCapacityM3)
    {
        var route = new HaulingRoute(
            Guid.NewGuid().ToString(),
            pickupName, dropoffName,
            minimumRate, perM3Rate,
            fullLoadRate, fullLoadCapacityM3);
        Routes.Add(route);
        Save();
    }

    public void RemoveRoute(HaulingRoute route)
    {
        Routes.Remove(route);
        Save();
    }

    public static double CalculatePerUnitCost(HaulingRoute route, double volumeM3)
    {
        return route.PerM3Rate * volumeM3;
    }

    private void Save()
    {
        _preferencesService.Preferences.HaulingRoutes = Routes.Select(r => new SavedHaulingRoute
        {
            Id = r.Id,
            PickupName = r.PickupName,
            DropoffName = r.DropoffName,
            MinimumRate = r.MinimumRate,
            PerM3Rate = r.PerM3Rate,
            FullLoadRate = r.FullLoadRate,
            FullLoadCapacityM3 = r.FullLoadCapacityM3
        }).ToList();
        _preferencesService.Save();
    }
}
