namespace EveOnline.Industry.Infrastructure.Local.Persistance;

/// <summary>
/// Flat DTO returned from the aggregate SQL query that summarizes market items.
/// One row per item type with aggregated price/volume stats.
/// </summary>
public class MarketItemSummaryDto
{
    public long TypeId { get; set; }
    public string TypeName { get; set; } = "";
    public string CategoryPath { get; set; } = "";
    public double? Volume { get; set; }
    public double? BestSellPrice { get; set; }
    public double? BestBuyPrice { get; set; }
    public long TotalSellVolume { get; set; }
    public long TotalBuyVolume { get; set; }
    public int SellOrderCount { get; set; }
    public int BuyOrderCount { get; set; }
}
