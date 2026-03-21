using System;
using EveOnline.Industry.Helpers;
using EveOnline.Industry.Services;
using EveOnline.Industry.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace EveOnline.Industry.Startup;

public static class UiInitializer
{
    public static void Initialize(IServiceProvider provider)
    {
        // Resolve ThemeService to trigger initialization (applies saved theme)
        provider.GetRequiredService<ThemeService>();

        // Initialize display format converters from saved preferences
        var userPrefs = provider.GetRequiredService<UserPreferencesService>();
        IskConverter.UseAccountingNegatives = userPrefs.Preferences.UseAccountingNegatives;
        SettingsViewModel.ApplyColorPalette(userPrefs.Preferences.NegativeColorPalette);
        DataGridColumnWidthBehavior.PreferencesService = userPrefs;
    }
}
