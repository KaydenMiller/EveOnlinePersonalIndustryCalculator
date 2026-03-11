using System;
using System.Collections.Generic;

namespace EveOnline.Industry.ViewModels;

public class RoundedMarketComparer : IComparer<MarketComparisonRow>
{
    private readonly string? _primaryProperty;
    private readonly bool _primaryDescending;
    private readonly double? _primaryRounding;
    private readonly string? _secondaryProperty;
    private readonly bool _secondaryDescending;

    public RoundedMarketComparer(
        string? primaryProperty,
        bool primaryDescending,
        double? primaryRounding,
        string? secondaryProperty,
        bool secondaryDescending)
    {
        _primaryProperty = primaryProperty;
        _primaryDescending = primaryDescending;
        _primaryRounding = primaryRounding;
        _secondaryProperty = secondaryProperty;
        _secondaryDescending = secondaryDescending;
    }

    public int Compare(MarketComparisonRow? x, MarketComparisonRow? y)
    {
        if (x is null && y is null) return 0;
        if (x is null) return 1;
        if (y is null) return -1;

        // Primary sort (with optional rounding)
        if (!string.IsNullOrEmpty(_primaryProperty))
        {
            var xVal = RoundValue(GetPropertyValue(x, _primaryProperty), _primaryRounding);
            var yVal = RoundValue(GetPropertyValue(y, _primaryProperty), _primaryRounding);
            var cmp = CompareNullable(xVal, yVal);
            if (_primaryDescending) cmp = -cmp;
            if (cmp != 0) return cmp;
        }

        // Secondary sort (no rounding)
        if (!string.IsNullOrEmpty(_secondaryProperty))
        {
            var xVal = GetPropertyValue(x, _secondaryProperty);
            var yVal = GetPropertyValue(y, _secondaryProperty);
            var cmp = CompareNullable(xVal, yVal);
            if (_secondaryDescending) cmp = -cmp;
            if (cmp != 0) return cmp;
        }

        return 0;
    }

    public double? GetRoundedPrimaryValue(MarketComparisonRow row)
    {
        if (string.IsNullOrEmpty(_primaryProperty))
            return null;

        return RoundValue(GetPropertyValue(row, _primaryProperty), _primaryRounding);
    }

    private static double? GetPropertyValue(MarketComparisonRow row, string propertyName) =>
        propertyName switch
        {
            "Margin" => row.Margin,
            "MarginPercent" => row.MarginPercent,
            "Volume" => row.Volume,
            "SourceMinSell" => row.SourceMinSell,
            "SourceMaxBuy" => row.SourceMaxBuy,
            "SourceSellVolume" => row.SourceSellVolume,
            "DestMinSell" => row.DestMinSell,
            "DestMaxBuy" => row.DestMaxBuy,
            "DestSellVolume" => row.DestSellVolume,
            "NetMargin" => row.NetMargin,
            "NetMarginPercent" => row.NetMarginPercent,
            "SourceMds" => row.SourceMds,
            "DestMds" => row.DestMds,
            _ => null
        };

    private static double? RoundValue(double? value, double? rounding)
    {
        if (value is null) return null;
        if (rounding is null or <= 0) return value;
        return Math.Floor(value.Value / rounding.Value) * rounding.Value;
    }

    private static int CompareNullable(double? x, double? y)
    {
        // Nulls sort last
        if (x is null && y is null) return 0;
        if (x is null) return 1;
        if (y is null) return -1;
        return x.Value.CompareTo(y.Value);
    }
}
