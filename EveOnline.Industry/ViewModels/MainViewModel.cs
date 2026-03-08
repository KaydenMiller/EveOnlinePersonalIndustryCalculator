using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EveOnline.Esi.Client;
using EveOnline.Industry.Services;

namespace EveOnline.Industry.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    [ObservableProperty]
    private string _greeting = "Welcome to Avalonia!";

    private readonly EsiClient _esi;
    private readonly AuthenticationService _authentication;

    public MainViewModel()
    {
    }

    public MainViewModel(
        EsiClient esi,
        AuthenticationService authentication)
    {
        _esi = esi;
        _authentication = authentication;
    }

    [RelayCommand]
    private async Task HandleAuthentication()
    {
        await _authentication.Authenticate();
    }

    [RelayCommand]
    private async Task EsiSync()
    {
    }
}
