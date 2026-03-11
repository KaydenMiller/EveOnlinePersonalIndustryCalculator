using EveOnline.Industry.Infrastructure.Local.Persistance;
using EveOnline.Industry.Services;

namespace EveOnline.Industry.ViewModels;

public class MarketComparisonRow
{
    public long TypeId { get; }
    public string TypeName { get; }
    public string Category { get; }
    public string IconUrl { get; }
    public double? Volume { get; }

    // Source side — all 4 price aggregations
    public double? SourceMinSell { get; }
    public double? SourceMaxSell { get; }
    public double? SourceMinBuy { get; }
    public double? SourceMaxBuy { get; }
    public long SourceSellVolume { get; }
    public long SourceBuyVolume { get; }

    // Destination side — all 4 price aggregations
    public double? DestMinSell { get; }
    public double? DestMaxSell { get; }
    public double? DestMinBuy { get; }
    public double? DestMaxBuy { get; }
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

        SourceMinSell = dto.SourceMinSell;
        SourceMaxSell = dto.SourceMaxSell;
        SourceMinBuy = dto.SourceMinBuy;
        SourceMaxBuy = dto.SourceMaxBuy;
        SourceSellVolume = dto.SourceSellVolume;
        SourceBuyVolume = dto.SourceBuyVolume;

        DestMinSell = dto.DestMinSell;
        DestMaxSell = dto.DestMaxSell;
        DestMinBuy = dto.DestMinBuy;
        DestMaxBuy = dto.DestMaxBuy;
        DestSellVolume = dto.DestSellVolume;
        DestBuyVolume = dto.DestBuyVolume;

        Margin = dto.Margin;
        MarginPercent = dto.MarginPercent;

        SellPriceDelta = (dto.DestMinSell.HasValue && dto.SourceMinSell.HasValue)
            ? dto.DestMinSell.Value - dto.SourceMinSell.Value
            : null;

        SourceSpread = (dto.SourceMinSell.HasValue && dto.SourceMaxBuy.HasValue && dto.SourceMinSell.Value > 0)
            ? (dto.SourceMinSell.Value - dto.SourceMaxBuy.Value) / dto.SourceMinSell.Value * 100.0
            : null;

        DestSpread = (dto.DestMinSell.HasValue && dto.DestMaxBuy.HasValue && dto.DestMinSell.Value > 0)
            ? (dto.DestMinSell.Value - dto.DestMaxBuy.Value) / dto.DestMinSell.Value * 100.0
            : null;
    }

    public double? GetSourcePrice(PriceCompareType type) => type switch
    {
        PriceCompareType.LowestSell  => SourceMinSell,
        PriceCompareType.HighestSell => SourceMaxSell,
        PriceCompareType.LowestBuy   => SourceMinBuy,
        PriceCompareType.HighestBuy  => SourceMaxBuy,
        _ => SourceMinSell
    };

    public double? GetDestPrice(PriceCompareType type) => type switch
    {
        PriceCompareType.LowestSell  => DestMinSell,
        PriceCompareType.HighestSell => DestMaxSell,
        PriceCompareType.LowestBuy   => DestMinBuy,
        PriceCompareType.HighestBuy  => DestMaxBuy,
        _ => DestMinSell
    };

    public long GetSourceVolume(PriceCompareType type) =>
        KnownStructure.IsSellType(type) ? SourceSellVolume : SourceBuyVolume;

    public long GetDestVolume(PriceCompareType type) =>
        KnownStructure.IsSellType(type) ? DestSellVolume : DestBuyVolume;
}
