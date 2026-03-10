using EveOnline.Industry.Infrastructure.Local.Persistance;

namespace EveOnline.Industry.ViewModels;

public class MarketComparisonRow
{
    public long TypeId { get; }
    public string TypeName { get; }
    public string Category { get; }
    public string IconUrl { get; }
    public double? Volume { get; }

    // Source side
    public double? SourceBestSell { get; }
    public double? SourceBestBuy { get; }
    public long SourceSellVolume { get; }
    public long SourceBuyVolume { get; }

    // Destination side
    public double? DestBestSell { get; }
    public double? DestBestBuy { get; }
    public long DestSellVolume { get; }
    public long DestBuyVolume { get; }

    // Computed
    public double? Margin { get; }
    public double? MarginPercent { get; }

    // Set by ViewModel after bucketed sort
    public double? RoundedSortValue { get; set; }

    // Set by ViewModel after hauling route selection
    public double? TransportCost { get; set; }
    public double? NetMargin { get; set; }
    public double? NetMarginPercent { get; set; }

    // Set by ViewModel when daily consumption is configured
    public double? SourceMds { get; set; }
    public double? DestMds { get; set; }
    public double? SellPriceDelta { get; }
    public double? SourceSpread { get; }
    public double? DestSpread { get; }

    public MarketComparisonRow(MarketComparisonDto dto)
    {
        TypeId = dto.TypeId;
        TypeName = dto.TypeName;
        IconUrl = $"https://images.evetech.net/types/{dto.TypeId}/icon?size=32";
        Volume = dto.Volume;

        // Convert pipe-delimited path to readable category
        Category = string.IsNullOrEmpty(dto.CategoryPath)
            ? "Unknown"
            : dto.CategoryPath.Replace("|", " > ");

        SourceBestSell = dto.SourceBestSell;
        SourceBestBuy = dto.SourceBestBuy;
        SourceSellVolume = dto.SourceSellVolume;
        SourceBuyVolume = dto.SourceBuyVolume;

        DestBestSell = dto.DestBestSell;
        DestBestBuy = dto.DestBestBuy;
        DestSellVolume = dto.DestSellVolume;
        DestBuyVolume = dto.DestBuyVolume;

        Margin = dto.Margin;
        MarginPercent = dto.MarginPercent;

        SellPriceDelta = (dto.DestBestSell.HasValue && dto.SourceBestSell.HasValue)
            ? dto.DestBestSell.Value - dto.SourceBestSell.Value
            : null;

        SourceSpread = (dto.SourceBestSell.HasValue && dto.SourceBestBuy.HasValue && dto.SourceBestSell.Value > 0)
            ? (dto.SourceBestSell.Value - dto.SourceBestBuy.Value) / dto.SourceBestSell.Value * 100.0
            : null;

        DestSpread = (dto.DestBestSell.HasValue && dto.DestBestBuy.HasValue && dto.DestBestSell.Value > 0)
            ? (dto.DestBestSell.Value - dto.DestBestBuy.Value) / dto.DestBestSell.Value * 100.0
            : null;
    }
}
