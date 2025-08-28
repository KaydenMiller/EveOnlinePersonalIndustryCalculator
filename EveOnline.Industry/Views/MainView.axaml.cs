using Avalonia.Controls;
using Avalonia.Interactivity;
using EveOnline.Industry.Services;
using EveOnline.Industry.ViewModels;

namespace EveOnline.Industry.Views;

public partial class MainView : UserControl
{
    private MainViewModel _viewModel;
    
    public MainView()
    {
        DataContextChanged += (o, args) =>
        {
            _viewModel = (MainViewModel)DataContext!;
        };
        
        InitializeComponent();
    }

    protected override void OnInitialized()
    {        
    }

    private void Login_OnClick(object? sender, RoutedEventArgs e)
    {
        _viewModel
            .HandleAuthentication(TopLevel.GetTopLevel(this)!)
            .ConfigureAwait(false);
    }

    private void EsiSync_OnClick(object? sender, RoutedEventArgs e)
    {
        _viewModel.EsiSync()
            .ConfigureAwait(false);
    }
}