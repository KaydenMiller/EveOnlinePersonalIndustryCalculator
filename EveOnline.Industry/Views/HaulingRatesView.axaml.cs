using Avalonia.Controls;
using EveOnline.Industry.ViewModels;

namespace EveOnline.Industry.Views;

public partial class HaulingRatesView : UserControl
{
    public HaulingRatesView()
    {
        InitializeComponent();

        RoutesGrid.CellEditEnded += (_, _) =>
        {
            if (DataContext is HaulingRatesViewModel vm)
            {
                vm.SaveRoutesCommand.Execute(null);
            }
        };
    }
}
