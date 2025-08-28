namespace EveOnline.Domain.Entities;

public partial class Skin
{
    public int SkinId { get; set; }

    public string? InternalName { get; set; }

    public int? SkinMaterialId { get; set; }
}
