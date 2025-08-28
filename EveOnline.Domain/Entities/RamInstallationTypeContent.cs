namespace EveOnline.Domain.Entities;

public partial class RamInstallationTypeContent
{
    public int InstallationTypeId { get; set; }

    public int AssemblyLineTypeId { get; set; }

    public int? Quantity { get; set; }
}
