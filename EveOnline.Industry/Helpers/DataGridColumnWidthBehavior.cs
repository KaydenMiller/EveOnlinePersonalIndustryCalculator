using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EveOnline.Industry.Services;

namespace EveOnline.Industry.Helpers;

/// <summary>
/// Attached behavior that persists DataGrid column widths and display order per grid.
/// Usage: helpers:DataGridColumnWidthBehavior.GridKey="ComparisonGrid"
/// Set DataGridColumnWidthBehavior.PreferencesService in App.axaml.cs during DI setup.
/// </summary>
public static class DataGridColumnWidthBehavior
{
    public static UserPreferencesService? PreferencesService { get; set; }

    public static readonly AttachedProperty<string?> GridKeyProperty =
        AvaloniaProperty.RegisterAttached<DataGrid, string?>("GridKey", typeof(DataGridColumnWidthBehavior));

    private static readonly Dictionary<DataGrid, Action> _cleanups = new();
    private static DispatcherTimer? _saveTimer;
    private static readonly HashSet<DataGrid> _pendingSaves = new();

    static DataGridColumnWidthBehavior()
    {
        GridKeyProperty.Changed.AddClassHandler<DataGrid>(OnGridKeyChanged);
    }

    public static string? GetGridKey(DataGrid element) => element.GetValue(GridKeyProperty);
    public static void SetGridKey(DataGrid element, string? value) => element.SetValue(GridKeyProperty, value);

    private static void OnGridKeyChanged(DataGrid dataGrid, AvaloniaPropertyChangedEventArgs e)
    {
        Cleanup(dataGrid);

        if (e.NewValue is not string gridKey || string.IsNullOrEmpty(gridKey))
            return;

        if (dataGrid.GetVisualRoot() is not null)
        {
            SetupGrid(dataGrid, gridKey);
        }
        else
        {
            void Handler(object? s, VisualTreeAttachmentEventArgs args)
            {
                dataGrid.AttachedToVisualTree -= Handler;
                Dispatcher.UIThread.Post(() => SetupGrid(dataGrid, gridKey), DispatcherPriority.Loaded);
            }
            dataGrid.AttachedToVisualTree += Handler;
        }
    }

    private static void SetupGrid(DataGrid dataGrid, string gridKey)
    {
        RestoreWidths(dataGrid, gridKey);
        RestoreOrder(dataGrid, gridKey);
        SubscribeToChanges(dataGrid);
    }

    private static void RestoreWidths(DataGrid dataGrid, string gridKey)
    {
        if (PreferencesService is null) return;
        if (!PreferencesService.Preferences.ColumnWidths.TryGetValue(gridKey, out var savedWidths)) return;

        for (var i = 0; i < dataGrid.Columns.Count; i++)
        {
            var col = dataGrid.Columns[i];
            var colKey = GetColumnKey(col, i);
            if (savedWidths.TryGetValue(colKey, out var width) && width > 0)
            {
                col.Width = new DataGridLength(width);
            }
        }
    }

    private static void RestoreOrder(DataGrid dataGrid, string gridKey)
    {
        if (PreferencesService is null) return;
        if (!PreferencesService.Preferences.ColumnOrder.TryGetValue(gridKey, out var savedOrder)) return;
        if (savedOrder.Count == 0) return;

        // Build mapping: saved key -> target display index
        var targetIndices = new Dictionary<string, int>();
        for (var i = 0; i < savedOrder.Count; i++)
            targetIndices[savedOrder[i]] = i;

        // Collect columns that have a saved position, sorted by target index.
        // Assigning DisplayIndex from lowest to highest avoids intermediate validation issues.
        var assignments = new List<(DataGridColumn Col, int Target)>();
        for (var i = 0; i < dataGrid.Columns.Count; i++)
        {
            var col = dataGrid.Columns[i];
            var colKey = GetColumnKey(col, i);
            if (targetIndices.TryGetValue(colKey, out var target) && target < dataGrid.Columns.Count)
                assignments.Add((col, target));
        }

        assignments.Sort((a, b) => a.Target.CompareTo(b.Target));
        foreach (var (col, target) in assignments)
            col.DisplayIndex = target;
    }

    private static void SubscribeToChanges(DataGrid dataGrid)
    {
        // Width changes on each column
        var handlers = new List<(DataGridColumn Col, EventHandler<AvaloniaPropertyChangedEventArgs> Handler)>();
        for (var i = 0; i < dataGrid.Columns.Count; i++)
        {
            var col = dataGrid.Columns[i];
            EventHandler<AvaloniaPropertyChangedEventArgs> handler = (_, args) =>
            {
                if (args.Property == DataGridColumn.WidthProperty)
                    ScheduleSave(dataGrid);
            };
            col.PropertyChanged += handler;
            handlers.Add((col, handler));
        }

        // Column reorder (DisplayIndex is not an AvaloniaProperty, so use DataGrid-level event)
        EventHandler<DataGridColumnEventArgs> reorderHandler = (_, _) => ScheduleSave(dataGrid);
        dataGrid.ColumnReordered += reorderHandler;

        _cleanups[dataGrid] = () =>
        {
            foreach (var (col, handler) in handlers)
                col.PropertyChanged -= handler;
            dataGrid.ColumnReordered -= reorderHandler;
        };

        dataGrid.DetachedFromVisualTree += OnDetached;
    }

    private static void OnDetached(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (sender is not DataGrid dg) return;
        dg.DetachedFromVisualTree -= OnDetached;

        if (_pendingSaves.Remove(dg))
        {
            SaveGrid(dg);
            PreferencesService?.Save();
        }

        Cleanup(dg);
    }

    private static void Cleanup(DataGrid dataGrid)
    {
        if (_cleanups.Remove(dataGrid, out var cleanup))
            cleanup();
        _pendingSaves.Remove(dataGrid);
    }

    private static void ScheduleSave(DataGrid dataGrid)
    {
        _pendingSaves.Add(dataGrid);

        if (_saveTimer is null)
        {
            _saveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
            _saveTimer.Tick += OnSaveTimerTick;
        }

        _saveTimer.Stop();
        _saveTimer.Start();
    }

    private static void OnSaveTimerTick(object? sender, EventArgs e)
    {
        _saveTimer?.Stop();
        if (PreferencesService is null) return;

        foreach (var dataGrid in _pendingSaves)
            SaveGrid(dataGrid);

        _pendingSaves.Clear();
        PreferencesService.Save();
    }

    private static void SaveGrid(DataGrid dataGrid)
    {
        if (PreferencesService is null) return;

        var gridKey = GetGridKey(dataGrid);
        if (string.IsNullOrEmpty(gridKey)) return;

        // Save widths
        var widths = new Dictionary<string, double>();
        for (var i = 0; i < dataGrid.Columns.Count; i++)
        {
            var col = dataGrid.Columns[i];
            if (col.ActualWidth <= 0) continue;
            widths[GetColumnKey(col, i)] = col.ActualWidth;
        }
        PreferencesService.Preferences.ColumnWidths[gridKey] = widths;

        // Save column order (keys in display-index order)
        var order = dataGrid.Columns
            .Select((col, i) => (Key: GetColumnKey(col, i), col.DisplayIndex))
            .OrderBy(x => x.DisplayIndex)
            .Select(x => x.Key)
            .ToList();
        PreferencesService.Preferences.ColumnOrder[gridKey] = order;
    }

    private static string GetColumnKey(DataGridColumn column, int index)
    {
        var header = column.Header?.ToString();
        return string.IsNullOrWhiteSpace(header) ? $"_{index}" : header;
    }
}
