using System;
using System.Collections.ObjectModel;
using System.Linq;

namespace EveOnline.Industry.Services;

public class WatchlistService
{
    private readonly UserPreferencesService _preferencesService;

    public ObservableCollection<WatchedItem> Items { get; } = new();

    public WatchlistService(UserPreferencesService preferencesService)
    {
        _preferencesService = preferencesService;

        foreach (var item in preferencesService.Preferences.WatchedItems)
        {
            Items.Add(item);
        }
    }

    public bool IsWatched(long typeId)
    {
        return Items.Any(i => i.TypeId == typeId);
    }

    public void Add(long typeId, string typeName)
    {
        if (IsWatched(typeId)) return;
        if (Items.Count >= 10) return;

        var item = new WatchedItem
        {
            TypeId = typeId,
            TypeName = typeName,
            AddedAt = DateTime.UtcNow.ToString("o")
        };

        Items.Add(item);
        Save();
    }

    public void Remove(long typeId)
    {
        var item = Items.FirstOrDefault(i => i.TypeId == typeId);
        if (item is not null)
        {
            Items.Remove(item);
            Save();
        }
    }

    public void Clear()
    {
        Items.Clear();
        Save();
    }

    private void Save()
    {
        _preferencesService.Preferences.WatchedItems = Items.ToList();
        _preferencesService.Save();
    }
}
