namespace EveOnline.Industry.Infrastructure.Local.Persistance;

/// <summary>
/// Flat DTO returned from the raw SQL comparison query.
/// Property names must match SQL column aliases exactly.
/// </summary>
public class MarketComparisonDto
{
    public long TypeId { get; set; }
    public string TypeName { get; set; } = string.Empty;
    public string CategoryPath { get; set; } = string.Empty;
    public double? Volume { get; set; }

    // Source side — 4 price aggregations
    public double? SourceMinSell { get; set; }
    public double? SourceMaxSell { get; set; }
    public double? SourceMinBuy { get; set; }
    public double? SourceMaxBuy { get; set; }
    public long SourceSellVolume { get; set; }
    public long SourceBuyVolume { get; set; }

    // Destination side — 4 price aggregations
    public double? DestMinSell { get; set; }
    public double? DestMaxSell { get; set; }
    public double? DestMinBuy { get; set; }
    public double? DestMaxBuy { get; set; }
    public long DestSellVolume { get; set; }
    public long DestBuyVolume { get; set; }

    // Computed
    public double? Margin { get; set; }
    public double? MarginPercent { get; set; }
}
