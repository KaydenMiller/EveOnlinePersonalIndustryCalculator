using Avalonia.Controls;
using EveOnline.Industry.Services;
using EveOnline.Industry.ViewModels;

namespace EveOnline.Industry.Views;

public partial class SettingsView : UserControl
{
    public SettingsView()
    {
        InitializeComponent();
    }

    public void OnSourceComparePriceChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (sender is ComboBox { DataContext: KnownStructure structure, SelectedItem: PriceCompareType price }
            && DataContext is SettingsViewModel vm)
        {
            structure.SourceComparePrice = price;
            vm.SaveStructureComparePrice();
        }
    }

    public void OnDestComparePriceChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (sender is ComboBox { DataContext: KnownStructure structure, SelectedItem: PriceCompareType price }
            && DataContext is SettingsViewModel vm)
        {
            structure.DestComparePrice = price;
            vm.SaveStructureComparePrice();
        }
    }
}
