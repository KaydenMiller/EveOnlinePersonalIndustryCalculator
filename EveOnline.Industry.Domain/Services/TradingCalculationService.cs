using System;

namespace EveOnline.Industry.Domain.Services;

/// <summary>
/// Pure domain calculation functions for trading, pricing, and market analysis.
/// </summary>
public static class TradingCalculationService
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

    /// <summary>
    /// Calculates Market Day Supply: sellVolume / dailyConsumption.
    /// Returns null if dailyConsumption is zero or negative.
    /// </summary>
    public static double? CalculateMds(long sellVolume, int dailyConsumption)
        => dailyConsumption > 0 ? (double)sellVolume / dailyConsumption : null;

    /// <summary>
    /// Calculates net margin after subtracting transport cost from gross margin.
    /// Returns null if margin is null.
    /// </summary>
    public static double? CalculateNetMargin(double? margin, double transportCost)
        => margin.HasValue ? margin.Value - transportCost : null;

    /// <summary>
    /// Calculates net margin as a percentage of source price.
    /// Returns null if netMargin is null or sourcePrice is null/zero.
    /// </summary>
    public static double? CalculateNetMarginPercent(double? netMargin, double? sourcePrice)
        => netMargin.HasValue && sourcePrice is > 0
            ? netMargin.Value / sourcePrice.Value * 100.0
            : null;
}
