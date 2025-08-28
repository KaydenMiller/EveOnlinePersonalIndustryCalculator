namespace EveOnline.Domain.Entities;

public partial class InvCategory
{
    public int CategoryId { get; set; }

    public string? CategoryName { get; set; }

    public int? IconId { get; set; }

    public bool? Published { get; set; }
}
