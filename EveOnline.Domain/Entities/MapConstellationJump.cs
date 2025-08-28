namespace EveOnline.Domain.Entities;

public partial class MapConstellationJump
{
    public int? FromRegionId { get; set; }

    public int FromConstellationId { get; set; }

    public int ToConstellationId { get; set; }

    public int? ToRegionId { get; set; }
}
