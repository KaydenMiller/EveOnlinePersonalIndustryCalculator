using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EveOnline.Esi.Client;
using EveOnline.Industry.Services;

namespace EveOnline.Industry.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    [ObservableProperty]
    private string _greeting = "Welcome to EPIC";

    [ObservableProperty]
    private string _statusMessage = "Ready";

    [ObservableProperty]
    private string _characterName = "";

    [ObservableProperty]
    private bool _isAuthenticated;

    [ObservableProperty]
    private bool _isSyncing;

    [ObservableProperty]
    private ViewModelBase? _currentView;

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
        try
        {
            StatusMessage = "Authenticating...";
            var name = await _authentication.Authenticate();

            if (name is not null)
            {
                CharacterName = name;
                IsAuthenticated = true;
                StatusMessage = $"Logged in as {name}";
            }
            else
            {
                StatusMessage = "Authentication cancelled";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Authentication failed: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task EsiSync()
    {
        try
        {
            IsSyncing = true;
            StatusMessage = "Syncing ESI data...";

            // TODO: Wire up IndustrySyncService
            await Task.Delay(100);

            StatusMessage = "Sync complete";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Sync failed: {ex.Message}";
        }
        finally
        {
            IsSyncing = false;
        }
    }

    [RelayCommand]
    private void NavigateToBlueprintLibrary()
    {
        CurrentView = new BlueprintLibraryViewModel();
        StatusMessage = "Blueprint Library";
    }
}
