using System.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace EveOnline.Industry.Views;

public partial class StructureOrdersView : UserControl
{
    public StructureOrdersView()
    {
        InitializeComponent();
        OrdersGrid.LoadingRowGroup += OnLoadingRowGroup;
    }

    private void OnLoadingRowGroup(object? sender, DataGridRowGroupHeaderEventArgs e)
    {
        // The visual tree isn't ready during the event, so defer to after layout
        Dispatcher.UIThread.Post(() =>
        {
            foreach (var toggle in e.RowGroupHeader.GetVisualDescendants().OfType<ToggleButton>())
            {
                toggle.IsChecked = false;
            }
        }, DispatcherPriority.Background);
    }
}
