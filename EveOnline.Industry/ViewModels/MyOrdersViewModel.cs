using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EveOnline.Core.Ids;
using EveOnline.Esi.Client;
using EveOnline.Esi.Client.Endpoints.Market.Models;

namespace EveOnline.Industry.ViewModels;

public partial class MyOrdersViewModel : ViewModelBase
{
    private readonly EsiClient _esi;
    private readonly CharacterId _characterId;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string? _errorMessage;

    public ObservableCollection<CharacterMarketOrder> Orders { get; } = new();

    public MyOrdersViewModel(EsiClient esi, CharacterId characterId)
    {
        _esi = esi;
        _characterId = characterId;
    }

    [RelayCommand]
    private async Task LoadOrders()
    {
        try
        {
            IsLoading = true;
            ErrorMessage = null;
            Orders.Clear();

            var orders = await _esi.Market.ListOpenOrdersFromCharacter(_characterId);

            foreach (var order in orders)
            {
                Orders.Add(order);
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Failed to load orders: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }
}
