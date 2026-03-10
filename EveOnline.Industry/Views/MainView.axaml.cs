using System.Threading.Tasks;
using Avalonia.Controls;
using EveOnline.Industry.ViewModels;

namespace EveOnline.Industry.Views;

public partial class MainView : UserControl
{
    public MainView()
    {
        InitializeComponent();

        DataContextChanged += (_, _) =>
        {
            if (DataContext is MainViewModel vm)
            {
                vm.ConfirmAction = ShowConfirmationDialog;
            }
        };
    }

    private async Task<bool> ShowConfirmationDialog(string title, string message)
    {
        var window = TopLevel.GetTopLevel(this) as Window;
        if (window is null)
            return true;

        var dialog = new ConfirmationDialog(title, message);
        var result = await dialog.ShowDialog<bool>(window);
        return result;
    }
}
