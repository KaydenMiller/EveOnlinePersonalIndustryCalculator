using System;
using System.Globalization;
using Avalonia;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace EveOnline.Industry.Helpers;

public class IskConverter : IValueConverter
{
    public static bool UseAccountingNegatives { get; set; }

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is null) return null;

        double d;
        if (value is double dv) d = dv;
        else if (value is decimal dec) d = (double)dec;
        else if (value is float f) d = f;
        else if (value is long l) d = l;
        else if (value is int i) d = i;
        else return value?.ToString();

        var format = parameter as string ?? "isk";
        var isNegative = d < 0;
        var abs = Math.Abs(d);

        string formatted = format.ToLowerInvariant() switch
        {
            "isk" => abs.ToString("#,##0.00", CultureInfo.InvariantCulture),
            "vol" => abs.ToString("#,##0", CultureInfo.InvariantCulture),
            "pct" => abs.ToString("F2", CultureInfo.InvariantCulture),
            "m3" => abs.ToString("#,##0.##", CultureInfo.InvariantCulture),
            _ => abs.ToString("#,##0.00", CultureInfo.InvariantCulture)
        };

        if (isNegative)
        {
            return UseAccountingNegatives ? $"({formatted})" : $"-{formatted}";
        }

        return formatted;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return BindingOperations.DoNothing;
    }
}

public class IskBrushConverter : IValueConverter
{
    public static IBrush? PositiveBrush { get; set; }
    public static IBrush? NegativeBrush { get; set; }

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is null) return AvaloniaProperty.UnsetValue;

        double d;
        if (value is double dv) d = dv;
        else if (value is decimal dec) d = (double)dec;
        else if (value is float f) d = f;
        else if (value is long l) d = l;
        else if (value is int i) d = i;
        else return AvaloniaProperty.UnsetValue;

        if (d > 0 && PositiveBrush is not null) return PositiveBrush;
        if (d < 0 && NegativeBrush is not null) return NegativeBrush;

        return AvaloniaProperty.UnsetValue;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return BindingOperations.DoNothing;
    }
}
