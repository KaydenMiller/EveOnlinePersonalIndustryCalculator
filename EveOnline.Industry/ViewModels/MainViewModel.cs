using System.Threading.Tasks;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using EveOnline.Industry.Services;

namespace EveOnline.Industry.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    [ObservableProperty] 
    private string _greeting = "Welcome to Avalonia!";
    
    private readonly AuthenticationService _authentication;

    public MainViewModel()
    {
        
    }
    
    public MainViewModel(
        AuthenticationService authentication)
    {
        _authentication = authentication;
    }

    public async Task HandleAuthentication(TopLevel topLevel)
    {
        await _authentication.Authenticate(topLevel);
    }
}