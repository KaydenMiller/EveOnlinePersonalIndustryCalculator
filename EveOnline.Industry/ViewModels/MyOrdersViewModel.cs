using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EveOnline.Core.Ids;
using EveOnline.Esi.Client;
using EveOnline.Esi.Client.Endpoints.Market.Models;
using EveOnline.Industry.Helpers;
using EveOnline.Industry.Services;

namespace EveOnline.Industry.ViewModels;

public partial class MyOrdersViewModel : ViewModelBase
{
    private readonly EsiClient _esi;
    private readonly CharacterId _characterId;
    private readonly ClipboardService? _clipboardService;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string? _errorMessage;

    public ObservableCollection<CharacterMarketOrder> Orders { get; } = new();

    public MyOrdersViewModel(EsiClient esi, CharacterId characterId, ClipboardService? clipboardService = null)
    {
        _esi = esi;
        _characterId = characterId;
        _clipboardService = clipboardService;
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

    [RelayCommand]
    private async Task CopyRow(CharacterMarketOrder? row)
    {
        if (row is null || _clipboardService is null) return;
        await _clipboardService.CopyRowAsync(KeyBindingHelper.FormatMyOrderRow(row));
    }

    [RelayCommand]
    private async Task CopyAllOrders()
    {
        if (_clipboardService is null) return;
        await _clipboardService.CopyGridAsync(Orders.Select(KeyBindingHelper.FormatMyOrderRow));
    }

    [RelayCommand]
    private async Task OpenMarketInGame(CharacterMarketOrder? row)
    {
        if (row is null) return;
        await _esi.Ui.OpenMarketDetailsAsync((int)row.MarketGroupId.Value);
    }
}
