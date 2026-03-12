using System;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using EveOnline.Industry.ViewModels;
using LiveChartsCore.SkiaSharpView.Avalonia;

namespace EveOnline.Industry.Views;

public partial class PriceHistoryView : UserControl
{
    private PriceHistoryViewModel? _vm;
    private CartesianChart? _priceChart;
    private CartesianChart? _indicatorChart;
    private CartesianChart? _volumeChart;
    private Grid? _lowerPanelGrid;
    private DispatcherTimer? _refreshTimer;

    public PriceHistoryView()
    {
        InitializeComponent();

        _priceChart = this.FindControl<CartesianChart>("PriceChart");
        _indicatorChart = this.FindControl<CartesianChart>("IndicatorChart");
        _volumeChart = this.FindControl<CartesianChart>("VolumeChart");
        _lowerPanelGrid = this.FindControl<Grid>("LowerPanelGrid");

        DataContextChanged += OnDataContextChanged;

        var splitter = this.FindControl<GridSplitter>("ChartSplitter");
        if (splitter is not null)
        {
            splitter.DragStarted += OnSplitterDragStarted;
            splitter.DragCompleted += OnSplitterDragCompleted;
        }
    }

    private void OnDataContextChanged(object? sender, System.EventArgs e)
    {
        if (_vm is not null)
            _vm.PropertyChanged -= OnViewModelPropertyChanged;

        _vm = DataContext as PriceHistoryViewModel;

        if (_vm is not null)
        {
            _vm.PropertyChanged += OnViewModelPropertyChanged;
            UpdateLowerPanelLayout();

            // When navigating back to this page, the VM already has data but charts
            // rendered at 0 height. Schedule a full refresh after layout settles.
            ScheduleChartRefresh();
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(PriceHistoryViewModel.ShowIndicatorPanel)
                           or nameof(PriceHistoryViewModel.ShowVolumeChart))
        {
            UpdateLowerPanelLayout();
        }
    }

    /// <summary>
    /// Updates row heights in the lower panel grid. When a chart transitions from
    /// hidden (0 height) to visible, schedules a full chart refresh so LiveCharts
    /// re-renders with the correct dimensions.
    /// </summary>
    private void UpdateLowerPanelLayout()
    {
        if (_lowerPanelGrid is null || _vm is null) return;

        var wasIndicatorVisible = _lowerPanelGrid.RowDefinitions[0].Height.Value > 0;
        var wasVolumeVisible = _lowerPanelGrid.RowDefinitions[2].Height.Value > 0;

        _lowerPanelGrid.RowDefinitions[0].Height = _vm.ShowIndicatorPanel
            ? new GridLength(1, GridUnitType.Star)
            : new GridLength(0);

        _lowerPanelGrid.RowDefinitions[2].Height = _vm.ShowVolumeChart
            ? new GridLength(1, GridUnitType.Star)
            : new GridLength(0);

        _lowerPanelGrid.InvalidateMeasure();

        // If any chart just gained space, schedule a full series refresh.
        // This forces LiveCharts to re-process the data at the new dimensions.
        var needRefresh = (_vm.ShowIndicatorPanel && !wasIndicatorVisible)
                       || (_vm.ShowVolumeChart && !wasVolumeVisible);

        if (needRefresh)
            ScheduleChartRefresh();
    }

    /// <summary>
    /// Schedules a chart refresh after a short delay, giving Avalonia time to
    /// complete its layout pass so charts have non-zero bounds when LiveCharts
    /// processes the new series arrays.
    /// </summary>
    private void ScheduleChartRefresh()
    {
        _refreshTimer?.Stop();
        _refreshTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(50)
        };
        _refreshTimer.Tick += (_, _) =>
        {
            _refreshTimer.Stop();
            _refreshTimer = null;
            _vm?.RefreshCharts();
        };
        _refreshTimer.Start();
    }

    private void OnSplitterDragStarted(object? sender, VectorEventArgs e)
    {
        // Hide charts synchronously before any drag movement to prevent SkiaSharp crash
        if (_priceChart is not null) _priceChart.IsVisible = false;
        if (_indicatorChart is not null) _indicatorChart.IsVisible = false;
        if (_volumeChart is not null) _volumeChart.IsVisible = false;

        if (_vm is not null)
            _vm.IsResizing = true;
    }

    private void OnSplitterDragCompleted(object? sender, VectorEventArgs e)
    {
        if (_vm is not null)
            _vm.IsResizing = false;

        // Restore visibility
        if (_priceChart is not null) _priceChart.IsVisible = true;
        if (_indicatorChart is not null) _indicatorChart.IsVisible = true;
        if (_volumeChart is not null) _volumeChart.IsVisible = true;

        // Full refresh after resize to re-render at new dimensions
        ScheduleChartRefresh();
    }
}
