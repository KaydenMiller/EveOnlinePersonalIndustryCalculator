using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EveOnline.Esi.Client;
using EveOnline.Esi.Client.Endpoints.Market.Models;
using EveOnline.Industry.Services;

namespace EveOnline.Industry.ViewModels;

public partial class StructureOrdersViewModel : ViewModelBase
{
    private readonly EsiClient _esi;
    private readonly StructureSettingsService _structureSettings;

    [ObservableProperty]
    private KnownStructure? _selectedStructure;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private int _currentPage = 1;

    public ObservableCollection<MarketOrder> Orders { get; } = new();

    public ObservableCollection<KnownStructure> Structures => _structureSettings.Structures;

    public StructureOrdersViewModel(EsiClient esi, StructureSettingsService structureSettings)
    {
        _esi = esi;
        _structureSettings = structureSettings;
    }

    partial void OnSelectedStructureChanged(KnownStructure? value)
    {
        CurrentPage = 1;
        if (value is not null)
        {
            LoadOrdersCommand.Execute(null);
        }
    }

    [RelayCommand]
    private async Task LoadOrders()
    {
        if (SelectedStructure is null)
            return;

        try
        {
            IsLoading = true;
            ErrorMessage = null;
            Orders.Clear();

            if (SelectedStructure.LocationType == MarketLocationType.NpcStation)
            {
                var regionOrders = await _esi.Market.ListOrdersInRegion(
                    SelectedStructure.RegionId,
                    OrderType.All,
                    typeId: null,
                    CurrentPage);

                foreach (var order in regionOrders.Where(o => o.LocationId.Value == SelectedStructure.StructureId.Value))
                {
                    Orders.Add(order);
                }
            }
            else
            {
                var orders = await _esi.Market.ListStructureOrders(SelectedStructure.StructureId, CurrentPage);

                foreach (var order in orders)
                {
                    Orders.Add(order);
                }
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
    private async Task NextPage()
    {
        CurrentPage++;
        await LoadOrders();
    }

    [RelayCommand]
    private async Task PreviousPage()
    {
        if (CurrentPage > 1)
        {
            CurrentPage--;
            await LoadOrders();
        }
    }
}
