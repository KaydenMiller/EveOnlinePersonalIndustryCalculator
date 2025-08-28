namespace EveOnline.Domain.Entities;

public partial class PlanetSchematic
{
    public int SchematicId { get; set; }

    public string? SchematicName { get; set; }

    public int? CycleTime { get; set; }
}
