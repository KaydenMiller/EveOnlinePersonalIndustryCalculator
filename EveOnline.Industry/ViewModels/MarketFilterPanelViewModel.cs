using System;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace EveOnline.Industry.ViewModels;

/// <summary>
/// Shared filter panel ViewModel. Parent pages populate <see cref="Groups"/> and
/// <see cref="Toggles"/> during construction, then subscribe to <see cref="Applied"/>
/// and <see cref="Cleared"/> events to react when the user clicks Apply/Clear.
/// </summary>
public partial class MarketFilterPanelViewModel : ObservableObject
{
    public ObservableCollection<FilterGroup> Groups { get; } = new();
    public ObservableCollection<FilterToggle> Toggles { get; } = new();

    public event Action? Applied;
    public event Action? Cleared;

    [RelayCommand]
    private void Apply() => Applied?.Invoke();

    [RelayCommand]
    private void Clear()
    {
        foreach (var group in Groups)
            foreach (var field in group.Fields)
                field.Clear();
        foreach (var toggle in Toggles)
            toggle.Clear();

        Cleared?.Invoke();
    }
}
