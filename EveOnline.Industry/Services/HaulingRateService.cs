using System;
using System.Collections.ObjectModel;
using System.Linq;

namespace EveOnline.Industry.Services;

public enum TransportRateType
{
    PerM3,
    Minimum,
    FullLoad
}

public class HaulingRoute
{
    public string Id { get; }
    public string PickupName { get; }
    public string DropoffName { get; }
    public double MinimumRate { get; set; }
    public double PerM3Rate { get; set; }
    public double? FullLoadRate { get; set; }
    public double? FullLoadCapacityM3 { get; set; }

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

    /// <summary>
    /// Per-unit transport cost for grid display. Uses the cheaper of per-m³ rate
    /// vs effective full-load rate. Does NOT apply minimum (that's per-shipment).
    /// </summary>
    public static double CalculatePerUnitCost(HaulingRoute route, double volumeM3)
    {
        var perM3Cost = route.PerM3Rate * volumeM3;

        if (route.EffectiveFullLoadPerM3.HasValue)
        {
            var fullLoadPerUnit = route.EffectiveFullLoadPerM3.Value * volumeM3;
            return Math.Min(perM3Cost, fullLoadPerUnit);
        }

        return perM3Cost;
    }

    /// <summary>
    /// Total transport cost for a shipment of N units. Applies minimum rate floor
    /// and optimizes against full-load pricing when available.
    /// </summary>
    public static (double Cost, TransportRateType RateType) CalculateTotalTransportCost(HaulingRoute route, double volumeM3PerUnit, int units)
    {
        var totalVolume = volumeM3PerUnit * units;

        // Per-m³ cost
        var rawPerM3Cost = route.PerM3Rate * totalVolume;
        var perM3RateType = TransportRateType.PerM3;

        // Apply minimum rate floor
        if (rawPerM3Cost < route.MinimumRate)
        {
            rawPerM3Cost = route.MinimumRate;
            perM3RateType = TransportRateType.Minimum;
        }

        // If full-load pricing is available, check if it's cheaper
        if (route.FullLoadRate.HasValue && route.FullLoadCapacityM3 is > 0)
        {
            var numLoads = Math.Ceiling(totalVolume / route.FullLoadCapacityM3.Value);
            var fullLoadCost = numLoads * route.FullLoadRate.Value;
            if (fullLoadCost < rawPerM3Cost)
                return (fullLoadCost, TransportRateType.FullLoad);
        }

        return (rawPerM3Cost, perM3RateType);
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
