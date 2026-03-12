using System.ComponentModel.DataAnnotations.Schema;
using EveOnline.Core.Ids;
using EveOnline.Industry.Domain.Events;
using NodaTime;
using NodaTime.Extensions;

namespace EveOnline.Industry.Domain.Aggregates.Market;

/// <summary>
/// Aggregate root representing the complete market state for a specific structure or station.
/// Persisted to LocalDB; rebuilt from ESI data during sync.
/// </summary>
public sealed class StructureMarket : AggregateRoot<StructureId>
{
    private readonly List<MarketItem> _items = new();

    /// <summary>Convenience alias for the inherited Id (StructureId).</summary>
    [NotMapped]
    public StructureId StructureId => Id;

    public string StructureName { get; set; } = string.Empty;
    public Instant SyncedAt { get; set; }
    public int TotalOrderCount { get; set; }

    public IReadOnlyList<MarketItem> Items => _items;

    /// <summary>Parameterless constructor for EF Core.</summary>
    public StructureMarket()
    {
    }

    public StructureMarket(StructureId structureId, string structureName) : base(structureId)
    {
        StructureName = structureName;
        SyncedAt = DateTimeOffset.UtcNow.ToInstant();
    }

    /// <summary>
    /// Adds an order to the appropriate market item, creating the item if it does not exist.
    /// </summary>
    public void AddOrder(long typeId, string typeName, string[] categoryPath, OrderInfo order, double? volume = null)
    {
        var item = _items.FirstOrDefault(i => i.TypeId == typeId);
        if (item is null)
        {
            item = new MarketItem(typeId, typeName, categoryPath, Id, volume);
            _items.Add(item);
        }

        item.AddOrder(order);
        TotalOrderCount++;
    }

    /// <summary>
    /// Marks this aggregate as synced and raises a MarketDataSyncedEvent.
    /// </summary>
    public void MarkSynced()
    {
        AddDomainEvent(new MarketDataSyncedEvent(StructureId, TotalOrderCount, SyncedAt));
    }

    /// <summary>
    /// Returns the market item for the given type, or null if no orders exist.
    /// </summary>
    public MarketItem? GetItem(long typeId) => _items.FirstOrDefault(i => i.TypeId == typeId);

    /// <summary>
    /// Returns all market items that have at least one sell order.
    /// </summary>
    public IEnumerable<MarketItem> GetItemsWithSellOrders() =>
        _items.Where(i => i.SellOrders.Count > 0);

    /// <summary>
    /// Returns all market items that have at least one buy order.
    /// </summary>
    public IEnumerable<MarketItem> GetItemsWithBuyOrders() =>
        _items.Where(i => i.BuyOrders.Count > 0);
}
