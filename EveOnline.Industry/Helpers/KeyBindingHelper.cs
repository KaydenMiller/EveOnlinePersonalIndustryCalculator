using System.Collections.Generic;
using EveOnline.Esi.Client.Endpoints.Market.Models;
using EveOnline.Industry.ViewModels;

namespace EveOnline.Industry.Helpers;

public static class KeyBindingHelper
{
    public static IEnumerable<(string header, string value)> FormatOrderRow(OrderDetailRow row)
    {
        yield return ("Price", row.Price.ToString("N2"));
        yield return ("Volume Remain", row.VolumeRemaining.ToString());
        yield return ("Volume Total", row.VolumeTotal.ToString());
        yield return ("Range", row.Range);
        yield return ("Issued", row.IssuedAt.ToString("yyyy-MM-dd HH:mm"));
        yield return ("Duration", row.Duration.ToString());
    }

    public static IEnumerable<(string header, string value)> FormatComparisonRow(MarketComparisonRow row)
    {
        yield return ("Item", row.TypeName);
        yield return ("Category", row.Category);
        yield return ("Src Min Sell", row.SourceMinSell?.ToString("N2") ?? "");
        yield return ("Src Max Buy", row.SourceMaxBuy?.ToString("N2") ?? "");
        yield return ("Src Vol", row.SourceSellVolume.ToString());
        yield return ("Dst Min Sell", row.DestMinSell?.ToString("N2") ?? "");
        yield return ("Dst Max Buy", row.DestMaxBuy?.ToString("N2") ?? "");
        yield return ("Dst Vol", row.DestSellVolume.ToString());
        yield return ("Vol m3", row.Volume?.ToString("N2") ?? "");
        yield return ("Margin", row.Margin?.ToString("N2") ?? "");
        yield return ("Margin %", row.MarginPercent?.ToString("N1") ?? "");
    }

    public static IEnumerable<(string header, string value)> FormatMyOrderRow(CharacterMarketOrder row)
    {
        yield return ("Type ID", row.MarketGroupId.Value.ToString());
        yield return ("Price", row.PerUnitPrice.ToString("N2"));
        yield return ("Volume", $"{row.VolumeRemaining}/{row.VolumeTotal}");
        yield return ("Buy/Sell", row.IsBuyOrder ? "Buy" : "Sell");
        yield return ("Issued", row.IssuedAtDate.ToString("yyyy-MM-dd HH:mm"));
        yield return ("Duration", row.Duration.ToString());
    }

    public static IEnumerable<(string header, string value)> FormatItemSummaryRow(MarketItemSummaryRow row)
    {
        yield return ("Item", row.TypeName);
        yield return ("Category", row.Category);
        yield return ("Best Sell", row.BestSellPrice?.ToString("N2") ?? "");
        yield return ("Best Buy", row.BestBuyPrice?.ToString("N2") ?? "");
        yield return ("Sell Vol", row.TotalSellVolume.ToString());
        yield return ("Buy Vol", row.TotalBuyVolume.ToString());
        yield return ("Sell Orders", row.SellOrderCount.ToString());
        yield return ("Buy Orders", row.BuyOrderCount.ToString());
    }
}
