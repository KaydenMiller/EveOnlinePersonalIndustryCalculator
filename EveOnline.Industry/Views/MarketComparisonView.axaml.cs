using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Data;
using EveOnline.Industry.ViewModels;

namespace EveOnline.Industry.Views;

public partial class MarketComparisonView : UserControl
{
    private MarketComparisonViewModel? _vm;

    public MarketComparisonView()
    {
        InitializeComponent();

        DataContextChanged += (_, _) =>
        {
            if (_vm is not null)
                _vm.PropertyChanged -= OnViewModelPropertyChanged;

            _vm = DataContext as MarketComparisonViewModel;

            if (_vm is not null)
                _vm.PropertyChanged += OnViewModelPropertyChanged;
        };
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MarketComparisonViewModel.ResultsView))
            UpdateSortIndicators();
    }

    private void UpdateSortIndicators()
    {
        if (_vm is null) return;

        var primaryProp = _vm.PrimarySortColumn.PropertyName;
        var secondaryProp = _vm.SecondarySortColumn.PropertyName;

        foreach (var column in ComparisonGrid.Columns)
        {
            string? path = null;
            if (column is DataGridBoundColumn boundColumn)
                path = (boundColumn.Binding as Binding)?.Path;

            if (primaryProp is not null && path == primaryProp)
            {
                column.SortDirection = _vm.PrimaryDescending
                    ? DataGridSortDirection.Descending
                    : DataGridSortDirection.Ascending;
            }
            else if (secondaryProp is not null && path == secondaryProp)
            {
                column.SortDirection = _vm.SecondaryDescending
                    ? DataGridSortDirection.Descending
                    : DataGridSortDirection.Ascending;
            }
            else
            {
                column.SortDirection = null;
            }
        }
    }
}
