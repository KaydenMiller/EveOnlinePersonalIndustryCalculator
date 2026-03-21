using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EveOnline.Core.Ids;
using EveOnline.Industry.Domain.Aggregates.Asset;
using EveOnline.Industry.Domain.Repositories;
using EveOnline.Industry.Helpers;

namespace EveOnline.Industry.ViewModels;

public partial class InventoryViewModel : ViewModelBase, IStatusProvider
{
    private readonly IAssetRepository? _assetRepository;
    private readonly List<(CharacterId Id, string Name)> _characters;

    private List<CharacterAsset> _allAssets = [];
    private CancellationTokenSource? _searchCts;

    [ObservableProperty]
    private IReadOnlyList<InventoryLocationNode> _locationNodes = [];

    [ObservableProperty]
    private InventoryLocationNode? _selectedLocation;

    [ObservableProperty]
    private IReadOnlyList<AssetRow> _assets = [];

    [ObservableProperty]
    private string? _searchText;

    [ObservableProperty]
    private string _statusText = "";

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string _selectedCharacterFilter = "All Characters";

    public ObservableCollection<string> CharacterFilterOptions { get; } = ["All Characters"];

    public string StatusBarText => StatusText;
    public event Action? StatusBarTextChanged;

    public InventoryViewModel()
    {
        _assetRepository = null;
        _characters = [];
    }

    public InventoryViewModel(IAssetRepository assetRepository, IEnumerable<(CharacterId Id, string Name)> characters)
    {
        _assetRepository = assetRepository;
        _characters = characters.ToList();

        foreach (var (_, name) in _characters)
            CharacterFilterOptions.Add(name);

        _ = LoadAssetsAsync();
    }

    partial void OnSelectedLocationChanged(InventoryLocationNode? value) => ApplyFilter();

    partial void OnSearchTextChanged(string? value) => _ = DebouncedSearchAsync();

    partial void OnSelectedCharacterFilterChanged(string value) => _ = LoadAssetsAsync();

    private async Task DebouncedSearchAsync()
    {
        _searchCts?.Cancel();
        _searchCts = new CancellationTokenSource();
        var token = _searchCts.Token;

        try
        {
            await Task.Delay(1000, token);
            ApplyFilter();
        }
        catch (OperationCanceledException)
        {
            // Debounced — new keystroke came in
        }
    }

    [RelayCommand]
    private async Task Refresh()
    {
        await LoadAssetsAsync();
    }

    private async Task LoadAssetsAsync()
    {
        if (_assetRepository is null) return;

        try
        {
            IsLoading = true;
            StatusText = "Loading assets...";

            var characterIds = GetSelectedCharacterIds();

            var assets = new List<CharacterAsset>();
            foreach (var characterId in characterIds)
            {
                var charAssets = await Task.Run(() => _assetRepository.GetAssetsAsync(characterId));
                assets.AddRange(charAssets);
            }

            _allAssets = assets;

            await BuildLocationNodesAsync();
            ApplyFilter();

            StatusText = $"{_allAssets.Count:N0} assets across {LocationNodes.Count - 1} location(s)";
        }
        catch (Exception ex)
        {
            StatusText = $"Failed to load assets: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }

        StatusBarTextChanged?.Invoke();
    }

    private async Task BuildLocationNodesAsync()
    {
        var locations = await Task.Run(() =>
            _allAssets
                .GroupBy(a => a.LocationId)
                .Select(g => (
                    LocationId: g.Key,
                    LocationName: g.FirstOrDefault(a => a.LocationName != null)?.LocationName
                        ?? g.First().LocationName,
                    LocationType: g.First().LocationType,
                    ItemCount: g.Count(),
                    UniqueTypeCount: g.Select(a => a.TypeId).Distinct().Count()))
                .ToList());

        var nodes = InventoryLocationNode.BuildLocationList(locations, _allAssets.Count);

        Dispatcher.UIThread.Post(() =>
        {
            LocationNodes = nodes;

            // Restore or default to "All Assets"
            SelectedLocation = nodes.Count > 0 ? nodes[0] : null;
        });
    }

    private void ApplyFilter()
    {
        var search = SearchText?.Trim();
        var selectedLocation = SelectedLocation;

        var filtered = Task.Run(() =>
        {
            IEnumerable<CharacterAsset> source = selectedLocation is null || selectedLocation.IsAllAssets
                ? _allAssets
                : _allAssets.Where(a => a.LocationId == selectedLocation.LocationId);

            if (!string.IsNullOrWhiteSpace(search) && search.Length >= 2)
            {
                source = source.Where(a =>
                    SearchHelpers.FuzzyMatch(a.TypeName, search) ||
                    (a.LocationName != null && SearchHelpers.FuzzyMatch(a.LocationName, search)));
            }

            return source
                .OrderBy(a => a.TypeName)
                .Take(500)
                .Select(a => new AssetRow
                {
                    ItemId = a.ItemId,
                    TypeId = a.TypeId,
                    TypeName = a.TypeName,
                    IconUrl = $"https://images.evetech.net/types/{a.TypeId}/icon?size=32",
                    Quantity = a.Quantity,
                    Volume = a.Volume,
                    IsSingleton = a.IsSingleton,
                    LocationFlag = a.LocationFlag,
                    LocationName = a.LocationName
                })
                .ToList();
        });

        filtered.ContinueWith(t =>
        {
            if (t.IsCompletedSuccessfully)
                Dispatcher.UIThread.Post(() => Assets = t.Result);
        });
    }

    private List<CharacterId> GetSelectedCharacterIds()
    {
        if (SelectedCharacterFilter == "All Characters")
            return _characters.Select(c => c.Id).ToList();

        var match = _characters.FirstOrDefault(c => c.Name == SelectedCharacterFilter);
        return match.Id == default ? [] : [match.Id];
    }
}
