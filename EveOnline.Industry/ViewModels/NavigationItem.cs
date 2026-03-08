using System;

namespace EveOnline.Industry.ViewModels;

public class NavigationItem
{
    public required string Label { get; init; }
    public string? IconGlyph { get; init; }
    public required Func<ViewModelBase> Factory { get; init; }
    public bool RequiresAuthentication { get; init; }
}
