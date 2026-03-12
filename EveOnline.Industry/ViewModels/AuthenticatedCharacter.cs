using CommunityToolkit.Mvvm.ComponentModel;
using EveOnline.Core.Ids;

namespace EveOnline.Industry.ViewModels;

/// <summary>
/// Display model for an authenticated EVE character in the character switcher UI.
/// </summary>
public partial class AuthenticatedCharacter : ObservableObject
{
    public CharacterId CharacterId { get; }
    public string Name { get; }
    public string PortraitUrl { get; }

    [ObservableProperty]
    private bool _isPrimary;

    public AuthenticatedCharacter(CharacterId characterId, string name, bool isPrimary = false)
    {
        CharacterId = characterId;
        Name = name;
        PortraitUrl = $"https://images.evetech.net/characters/{(long)characterId}/portrait?size=64";
        IsPrimary = isPrimary;
    }
}
