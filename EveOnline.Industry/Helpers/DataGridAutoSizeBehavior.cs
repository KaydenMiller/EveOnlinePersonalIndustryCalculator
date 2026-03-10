using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace EveOnline.Industry.Helpers;

/// <summary>
/// Attached behavior that enables Excel-like double-click on column header
/// to auto-size the column to fit its content.
/// Usage: helpers:DataGridAutoSizeBehavior.EnableAutoSize="True"
/// </summary>
public static class DataGridAutoSizeBehavior
{
    public static readonly AttachedProperty<bool> EnableAutoSizeProperty =
        AvaloniaProperty.RegisterAttached<DataGrid, bool>("EnableAutoSize", typeof(DataGridAutoSizeBehavior));

    static DataGridAutoSizeBehavior()
    {
        EnableAutoSizeProperty.Changed.AddClassHandler<DataGrid>(OnEnableAutoSizeChanged);
    }

    public static bool GetEnableAutoSize(DataGrid element) => element.GetValue(EnableAutoSizeProperty);
    public static void SetEnableAutoSize(DataGrid element, bool value) => element.SetValue(EnableAutoSizeProperty, value);

    private static void OnEnableAutoSizeChanged(DataGrid dataGrid, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.NewValue is true)
        {
            dataGrid.DoubleTapped += OnDoubleTapped;
        }
        else
        {
            dataGrid.DoubleTapped -= OnDoubleTapped;
        }
    }

    private static void OnDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (sender is not DataGrid dataGrid) return;
        if (e.Source is not Visual source) return;

        // Walk up from the source to find a DataGridColumnHeader
        var header = source as DataGridColumnHeader
                     ?? source.GetVisualAncestors().OfType<DataGridColumnHeader>().FirstOrDefault();

        if (header is null) return;

        // Find the index of this header among its siblings in the visual tree
        var parent = header.GetVisualParent();
        if (parent is null) return;

        var headers = parent.GetVisualChildren().OfType<DataGridColumnHeader>().ToList();
        var index = headers.IndexOf(header);

        if (index >= 0 && index < dataGrid.Columns.Count)
        {
            dataGrid.Columns[index].Width = DataGridLength.Auto;
        }
    }
}
