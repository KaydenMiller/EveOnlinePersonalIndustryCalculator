namespace EveOnline.Domain.Entities;

public partial class WarCombatZone
{
    public int CombatZoneId { get; set; }

    public string? CombatZoneName { get; set; }

    public int? FactionId { get; set; }

    public int? CenterSystemId { get; set; }

    public string? Description { get; set; }
}
