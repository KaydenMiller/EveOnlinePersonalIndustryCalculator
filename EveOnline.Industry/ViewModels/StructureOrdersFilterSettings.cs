namespace EveOnline.Industry.ViewModels;

public class StructureOrdersFilterSettings
{
    public double? MinSellPrice { get; set; }
    public double? MaxSellPrice { get; set; }
    public double? MinBuyPrice { get; set; }
    public double? MaxBuyPrice { get; set; }
    public long? MinSellVolume { get; set; }
    public long? MaxSellVolume { get; set; }
    public long? MinBuyVolume { get; set; }
    public long? MaxBuyVolume { get; set; }
    public bool HideNoSellOrders { get; set; }
    public bool HideNoBuyOrders { get; set; }
}
