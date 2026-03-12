using System;
using System.Collections.ObjectModel;
using System.Linq;
using EveOnline.Industry.Domain.ValueObjects;

namespace EveOnline.Industry.Services;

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

    public void Save()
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
