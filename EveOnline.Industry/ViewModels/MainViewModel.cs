using System.Threading.Tasks;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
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

    public async Task HandleAuthentication(TopLevel topLevel)
    {
        await _authentication.Authenticate(topLevel);
    }

    public async Task EsiSync()
    {
           
    }
}