using Avalonia.Controls;
using Avalonia.Input;
using EveOnline.Industry.ViewModels;

namespace EveOnline.Industry.Views;

public partial class ProductionChainView : UserControl
{
    public ProductionChainView()
    {
        InitializeComponent();
    }

    private void OnSearchKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is not ProductionChainViewModel vm) return;

        if (e.Key == Key.Enter)
        {
            vm.ExecuteSearchCommand.Execute(null);
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            vm.ClearSearchCommand.Execute(null);
            e.Handled = true;
        }
    }
}
