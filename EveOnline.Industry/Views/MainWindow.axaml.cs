using Avalonia.Controls;
using EveOnline.Industry.ViewModels;

namespace EveOnline.Industry.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    
    public MainWindow()
    {
        _viewModel = (MainViewModel)DataContext!;
        InitializeComponent();
    }
}