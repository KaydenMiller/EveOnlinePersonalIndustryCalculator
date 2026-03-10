using EveOnline.Industry.Infrastructure.Local.Persistance;

namespace EveOnline.Industry.ViewModels;

public class MarketItemSummaryRow
{
    public long TypeId { get; }
    public string TypeName { get; }
    public string IconUrl { get; }
    public string Category { get; }
    public string RootCategory { get; }
    public string[] CategorySegments { get; }
    public double? Volume { get; }
    public double? BestSellPrice { get; }
    public double? BestBuyPrice { get; }
    public long TotalSellVolume { get; }
    public long TotalBuyVolume { get; }
    public int SellOrderCount { get; }
    public int BuyOrderCount { get; }

    public MarketItemSummaryRow(MarketItemSummaryDto dto)
    {
        TypeId = dto.TypeId;
        TypeName = dto.TypeName;
        IconUrl = $"https://images.evetech.net/types/{dto.TypeId}/icon?size=32";
        Volume = dto.Volume;
        BestSellPrice = dto.BestSellPrice;
        BestBuyPrice = dto.BestBuyPrice;
        TotalSellVolume = dto.TotalSellVolume;
        TotalBuyVolume = dto.TotalBuyVolume;
        SellOrderCount = dto.SellOrderCount;
        BuyOrderCount = dto.BuyOrderCount;

        CategorySegments = string.IsNullOrEmpty(dto.CategoryPath)
            ? ["Unknown"]
            : dto.CategoryPath.Split('|');

        // Convert pipe-delimited path to readable category
        Category = string.IsNullOrEmpty(dto.CategoryPath)
            ? "Unknown"
            : dto.CategoryPath.Replace("|", " > ");

        RootCategory = CategorySegments[0];
    }
}
