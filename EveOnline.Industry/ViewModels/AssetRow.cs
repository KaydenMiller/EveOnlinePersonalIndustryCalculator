namespace EveOnline.Industry.ViewModels;

/// <summary>Row DTO for the inventory DataGrid.</summary>
public class AssetRow
{
    public long ItemId { get; init; }
    public int TypeId { get; init; }
    public string TypeName { get; init; } = "";
    public string IconUrl { get; init; } = "";
    public int Quantity { get; init; }
    public double? Volume { get; init; }
    public double? TotalVolume => Volume.HasValue ? Volume.Value * Quantity : null;
    public bool IsSingleton { get; init; }
    public string LocationFlag { get; init; } = "";
    public string? LocationName { get; init; }
    public string? DisplayName => IsSingleton && !string.IsNullOrEmpty(LocationName)
        ? $"{TypeName} ({LocationName})"
        : TypeName;
}
