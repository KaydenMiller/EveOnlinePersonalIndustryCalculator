using System.ComponentModel.DataAnnotations.Schema;
using EveOnline.Core.Ids;

namespace EveOnline.Industry.Domain.Aggregates.Market;

/// <summary>
/// Entity representing a tradeable item type within a structure's market,
/// grouping all associated buy and sell orders.
/// Persisted with a surrogate auto-increment PK.
/// </summary>
public sealed class MarketItem : Entity<int>
{
    private readonly List<OrderInfo> _orders = new();

    public StructureId StructureId { get; set; }
    public long TypeId { get; set; }
    public string TypeName { get; set; } = string.Empty;

    /// <summary>Item volume in m³ per unit, from the SDE.</summary>
    public double? Volume { get; set; }

    /// <summary>Market group category path stored as pipe-delimited string for SQLite.</summary>
    public string CategoryPathRaw { get; set; } = string.Empty;

    [NotMapped]
    public string[] CategoryPath => string.IsNullOrEmpty(CategoryPathRaw)
        ? ["Unknown"]
        : CategoryPathRaw.Split('|');

    public IReadOnlyList<OrderInfo> Orders => _orders;

    [NotMapped]
    public IReadOnlyList<OrderInfo> BuyOrders => _orders.Where(o => o.IsBuyOrder).ToList();

    [NotMapped]
    public IReadOnlyList<OrderInfo> SellOrders => _orders.Where(o => !o.IsBuyOrder).ToList();

    [NotMapped]
    public double? BestBuyPrice => BuyOrders.Count > 0
        ? BuyOrders.Max(o => o.Price)
        : null;

    [NotMapped]
    public double? BestSellPrice => SellOrders.Count > 0
        ? SellOrders.Min(o => o.Price)
        : null;

    [NotMapped]
    public long TotalBuyVolume => BuyOrders.Sum(o => o.VolumeRemaining);

    [NotMapped]
    public long TotalSellVolume => SellOrders.Sum(o => o.VolumeRemaining);

    /// <summary>Parameterless constructor for EF Core.</summary>
    public MarketItem()
    {
    }

    public MarketItem(long typeId, string typeName, string[] categoryPath, StructureId structureId, double? volume = null)
    {
        TypeId = typeId;
        TypeName = typeName;
        CategoryPathRaw = string.Join('|', categoryPath);
        StructureId = structureId;
        Volume = volume;
    }

    internal void AddOrder(OrderInfo order)
    {
        _orders.Add(order);
    }
}
