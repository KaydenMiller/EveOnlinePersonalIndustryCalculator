namespace EveOnline.Industry.ViewModels;

public class MarketComparisonFilterSettings
{
    public double? MinSellPrice { get; set; }
    public double? MaxSellPrice { get; set; }
    public long? MinSellVolume { get; set; }
    public long? MaxSellVolume { get; set; }
    public long? MinDestSellVolume { get; set; }
    public long? MaxDestSellVolume { get; set; }
    public double? MinMargin { get; set; }
    public double? MaxMargin { get; set; }
    public double? MinMarginPercent { get; set; }
    public double? MaxMarginPercent { get; set; }
    public double? MinVolume { get; set; }
    public double? MaxVolume { get; set; }
    public int MaxResults { get; set; } = 500;
}
