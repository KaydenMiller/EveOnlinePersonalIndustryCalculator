namespace EveOnline.Domain.Entities;

public partial class IndustryActivityMaterial
{
    public int? TypeId { get; set; }

    public int? ActivityId { get; set; }

    public int? MaterialTypeId { get; set; }

    public int? Quantity { get; set; }
}
