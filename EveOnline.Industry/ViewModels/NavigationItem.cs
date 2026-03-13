using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace EveOnline.Industry.ViewModels;

public partial class NavigationItem : ObservableObject
{
    public required string Label { get; init; }
    public string? IconGlyph { get; init; }
    public required Func<ViewModelBase> Factory { get; init; }
    public bool RequiresAuthentication { get; init; }
    public string? Category { get; init; }

    /// <summary>
    /// When true, the ViewModel instance is cached and reused across navigations
    /// so that in-session state (selections, loaded data) survives navigation.
    /// </summary>
    public bool CacheInstance { get; init; }

    [ObservableProperty]
    private bool _isSelected;

    private ViewModelBase? _cachedInstance;

    /// <summary>
    /// Returns the cached ViewModel instance if caching is enabled,
    /// otherwise creates a new instance each time.
    /// </summary>
    public ViewModelBase GetOrCreateInstance()
    {
        if (!CacheInstance)
            return Factory();

        return _cachedInstance ??= Factory();
    }

    /// <summary>
    /// Clears the cached instance (e.g., on logout when state should be reset).
    /// </summary>
    public void ClearCache() => _cachedInstance = null;
}

/// <summary>
/// A group of navigation items under a category header.
/// </summary>
public class NavigationGroup
{
    public string Header { get; }
    public NavigationItem[] Items { get; }

    public NavigationGroup(string header, NavigationItem[] items)
    {
        Header = header;
        Items = items;
    }
}
