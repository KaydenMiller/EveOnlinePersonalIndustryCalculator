namespace EveOnline.Industry.ViewModels;

public class MarketComparisonSortSettings
{
    public string? PrimarySortProperty { get; set; } = "MarginPercent";
    public bool PrimaryDescending { get; set; } = true;
    public double? PrimaryRounding { get; set; }
    public string? SecondarySortProperty { get; set; }
    public bool SecondaryDescending { get; set; }
}
