namespace EveOnline.Industry.Domain.Aggregates.Market;

/// <summary>
/// Entity representing a single market order within the domain.
/// Id is the ESI OrderId (natural key).
/// </summary>
public sealed class OrderInfo : Entity<long>
{
    public int MarketItemId { get; set; }
    public bool IsBuyOrder { get; set; }
    public double Price { get; set; }
    public long VolumeRemaining { get; set; }
    public long VolumeTotal { get; set; }
    public int Duration { get; set; }
    public DateTimeOffset IssuedAt { get; set; }
    public long LocationId { get; set; }
    public string Range { get; set; } = string.Empty;

    /// <summary>Parameterless constructor for EF Core.</summary>
    public OrderInfo()
    {
    }

    public OrderInfo(
        long orderId,
        bool isBuyOrder,
        double price,
        long volumeRemaining,
        long volumeTotal,
        int duration,
        DateTimeOffset issuedAt,
        long locationId,
        string range) : base(orderId)
    {
        IsBuyOrder = isBuyOrder;
        Price = price;
        VolumeRemaining = volumeRemaining;
        VolumeTotal = volumeTotal;
        Duration = duration;
        IssuedAt = issuedAt;
        LocationId = locationId;
        Range = range;
    }
}
