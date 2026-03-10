using Avalonia.Controls;
using Avalonia.Interactivity;

namespace EveOnline.Industry.Views;

public partial class ConfirmationDialog : Window
{
    public ConfirmationDialog()
    {
        InitializeComponent();
    }

    public ConfirmationDialog(string title, string message) : this()
    {
        Title = title;
        MessageText.Text = message;

        YesButton.Click += OnYesClick;
        NoButton.Click += OnNoClick;
    }

    private void OnYesClick(object? sender, RoutedEventArgs e) => Close(true);
    private void OnNoClick(object? sender, RoutedEventArgs e) => Close(false);
}
