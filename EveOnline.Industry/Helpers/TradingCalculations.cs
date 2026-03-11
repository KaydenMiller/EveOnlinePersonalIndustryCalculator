using System;

namespace EveOnline.Industry.Helpers;

/// <summary>
/// Pure calculation functions extracted from ViewModels for testability.
/// These will move to Domain services in a future DDD refactoring phase.
/// </summary>
public static class TradingCalculations
{
    public static double CalculateBuyCost(double pricePerUnit, int units)
        => pricePerUnit * units;

    public static double CalculateGrossRevenue(double pricePerUnit, int units)
        => pricePerUnit * units;

    public static double CalculateBrokerFee(double buyCost, double brokerFeePercent)
        => buyCost * brokerFeePercent / 100.0;

    public static double CalculateSalesTax(double grossRevenue, double salesTaxPercent)
        => grossRevenue * salesTaxPercent / 100.0;

    public static double CalculateNetProfit(double grossRevenue, double totalCost)
        => grossRevenue - totalCost;

    public static double CalculateIskPerM3(double netProfit, double totalVolumeM3)
        => totalVolumeM3 > 0 ? netProfit / totalVolumeM3 : 0;

    public static int CalculateMaxUnitsPerLoad(double capacityM3, double volumePerUnitM3)
        => volumePerUnitM3 > 0 ? (int)Math.Floor(capacityM3 / volumePerUnitM3) : 0;

    /// <summary>
    /// Calculates spread percentage: (bestSell - bestBuy) / bestSell * 100.
    /// Returns null if bestSell is null, zero, or bestBuy is null.
    /// </summary>
    public static double? CalculateSpread(double? bestSell, double? bestBuy)
    {
        if (bestSell is not > 0 || !bestBuy.HasValue)
            return null;

        return (bestSell.Value - bestBuy.Value) / bestSell.Value * 100.0;
    }
}
