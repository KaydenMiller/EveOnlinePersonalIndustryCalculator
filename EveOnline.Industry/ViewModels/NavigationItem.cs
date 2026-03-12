using System;

namespace EveOnline.Industry.ViewModels;

public class NavigationItem
{
    public required string Label { get; init; }
    public string? IconGlyph { get; init; }
    public required Func<ViewModelBase> Factory { get; init; }
    public bool RequiresAuthentication { get; init; }

    /// <summary>
    /// When true, the ViewModel instance is cached and reused across navigations
    /// so that in-session state (selections, loaded data) survives navigation.
    /// </summary>
    public bool CacheInstance { get; init; }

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
