using System.Collections.Generic;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace EveOnline.Industry.ViewModels;

/// <summary>
/// A labeled text-input filter field. Used by <see cref="MarketFilterPanelViewModel"/>
/// to render a labeled TextBox with watermark. The text is parsed to a numeric value
/// via <see cref="AsDouble"/>/<see cref="AsLong"/>/<see cref="AsInt"/>.
/// </summary>
public partial class FilterField : ObservableObject
{
    [ObservableProperty]
    private string? _text;

    public string Label { get; }
    public string Watermark { get; }
    public double Width { get; }
    public string? DefaultValue { get; }

    public FilterField(string label, string watermark = "", double width = 120, string? defaultValue = null)
    {
        Label = label;
        Watermark = watermark;
        Width = width;
        DefaultValue = defaultValue;
        _text = defaultValue;
    }

    public double? AsDouble() => double.TryParse(Text?.Replace(",", ""), CultureInfo.InvariantCulture, out var v) ? v : null;
    public long? AsLong() => long.TryParse(Text?.Replace(",", ""), CultureInfo.InvariantCulture, out var v) ? v : null;
    public int? AsInt() => int.TryParse(Text?.Replace(",", ""), CultureInfo.InvariantCulture, out var v) ? v : null;

    public void Clear() => Text = DefaultValue;
}

/// <summary>
/// A named group of related filter fields, rendered with a header label.
/// </summary>
public class FilterGroup
{
    public string Header { get; }
    public List<FilterField> Fields { get; } = new();

    public FilterGroup(string header) => Header = header;

    public FilterGroup(string header, params FilterField[] fields) : this(header)
    {
        Fields.AddRange(fields);
    }
}

/// <summary>
/// A labeled boolean toggle. Used by <see cref="MarketFilterPanelViewModel"/>
/// to render a CheckBox.
/// </summary>
public partial class FilterToggle : ObservableObject
{
    [ObservableProperty]
    private bool _isChecked;

    public string Label { get; }

    public FilterToggle(string label)
    {
        Label = label;
    }

    public void Clear() => IsChecked = false;
}
