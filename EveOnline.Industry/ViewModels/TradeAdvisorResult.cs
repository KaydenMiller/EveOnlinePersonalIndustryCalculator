namespace EveOnline.Industry.ViewModels;

public class TradeAdvisorResult
{
    // Item info
    public int Rank { get; set; }
    public long TypeId { get; set; }
    public string TypeName { get; set; } = "";
    public string Category { get; set; } = "";
    public string IconUrl { get; set; } = "";
    public double VolumePerUnit { get; set; }

    // Trade details
    public int Units { get; set; }
    public double BuyPricePerUnit { get; set; }
    public double SellPricePerUnit { get; set; }

    // Costs
    public double TotalBuyCost { get; set; }
    public double TransportCost { get; set; }
    public string? TransportRateLabel { get; set; }
    public double BrokerFee { get; set; }
    public double SalesTax { get; set; }
    public double TotalCost { get; set; }

    // Revenue
    public double GrossRevenue { get; set; }
    public double NetProfit { get; set; }

    // Metrics
    public double RoiPercent { get; set; }
    public double CargoM3 { get; set; }
    public double IskPerM3 { get; set; }
    public double? DaysToSell { get; set; }
    public double? IskPerDay { get; set; }

    // Availability & volume
    public long SourceAvailable { get; set; }
    public long DestAvailable { get; set; }
    public double AvgDailyVolume { get; set; }

    // Combined fees for grid display
    public double TotalFees => BrokerFee + SalesTax;
}
