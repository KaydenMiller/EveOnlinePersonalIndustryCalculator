using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;

namespace EveOnline.Industry.Services;

public record FactionTheme(
    string Name,
    string Description,
    Color AccentColor,
    Color AccentLight1,
    Color AccentLight2,
    Color AccentLight3,
    Color AccentDark1,
    Color AccentDark2,
    Color AccentDark3)
{
    public ISolidColorBrush AccentBrush => new SolidColorBrush(AccentColor);
}

public partial class ThemeService : ObservableObject
{
    private readonly UserPreferencesService? _preferencesService;

    public static readonly IReadOnlyList<FactionTheme> Themes =
    [
        new FactionTheme(
            "Default", "Standard EVE Online teal",
            Color.Parse("#40B0C0"),
            Color.Parse("#5CC0D0"), Color.Parse("#78D0E0"), Color.Parse("#94E0F0"),
            Color.Parse("#309098"), Color.Parse("#207078"), Color.Parse("#105058")),
        new FactionTheme(
            "Amarr Empire", "Imperial gold and bronze",
            Color.Parse("#C8A951"),
            Color.Parse("#D4B96A"), Color.Parse("#E0C983"), Color.Parse("#ECD99C"),
            Color.Parse("#A08940"), Color.Parse("#786930"), Color.Parse("#504920")),
        new FactionTheme(
            "Caldari State", "Corporate steel blue",
            Color.Parse("#5A8AAA"),
            Color.Parse("#6E9CBA"), Color.Parse("#82AECA"), Color.Parse("#96C0DA"),
            Color.Parse("#487088"), Color.Parse("#365666"), Color.Parse("#243C44")),
        new FactionTheme(
            "Gallente Federation", "Organic teal-green",
            Color.Parse("#4A8A68"),
            Color.Parse("#5E9C7A"), Color.Parse("#72AE8C"), Color.Parse("#86C09E"),
            Color.Parse("#3A7054"), Color.Parse("#2A5640"), Color.Parse("#1A3C2C")),
        new FactionTheme(
            "Minmatar Republic", "Tribal ember and rust",
            Color.Parse("#C05A28"),
            Color.Parse("#D06E3E"), Color.Parse("#E08254"), Color.Parse("#F0966A"),
            Color.Parse("#984820"), Color.Parse("#703618"), Color.Parse("#482410")),
    ];

    [ObservableProperty]
    private FactionTheme _selectedTheme = Themes[0];

    private ResourceDictionary? _currentThemeDictionary;

    public ThemeService()
    {
        // Design-time constructor
    }

    public ThemeService(UserPreferencesService preferencesService)
    {
        _preferencesService = preferencesService;
        var savedName = preferencesService.Preferences.SelectedThemeName;
        var theme = Themes.FirstOrDefault(t => t.Name == savedName) ?? Themes[0];
        _selectedTheme = theme;
        ApplyTheme(theme);
    }

    partial void OnSelectedThemeChanged(FactionTheme value)
    {
        ApplyTheme(value);

        if (_preferencesService is not null)
        {
            _preferencesService.Preferences.SelectedThemeName = value.Name;
            _preferencesService.Save();
        }
    }

    public void ApplyTheme(FactionTheme theme)
    {
        var app = Application.Current!;

        if (_currentThemeDictionary is not null)
            app.Resources.MergedDictionaries.Remove(_currentThemeDictionary);

        var darkResources = new ResourceDictionary();
        darkResources["SystemAccentColor"] = theme.AccentColor;
        darkResources["SystemAccentColorDark1"] = theme.AccentDark1;
        darkResources["SystemAccentColorDark2"] = theme.AccentDark2;
        darkResources["SystemAccentColorDark3"] = theme.AccentDark3;
        darkResources["SystemAccentColorLight1"] = theme.AccentLight1;
        darkResources["SystemAccentColorLight2"] = theme.AccentLight2;
        darkResources["SystemAccentColorLight3"] = theme.AccentLight3;

        var container = new ResourceDictionary();
        container.ThemeDictionaries[ThemeVariant.Dark] = darkResources;

        app.Resources.MergedDictionaries.Add(container);
        _currentThemeDictionary = container;
    }
}
