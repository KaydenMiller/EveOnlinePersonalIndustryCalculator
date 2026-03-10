using System;
using EveOnline.Industry.Infrastructure.Local.Persistance;

namespace EveOnline.Industry.ViewModels;

public class OrderDetailRow
{
    public long OrderId { get; }
    public bool IsBuyOrder { get; }
    public double Price { get; }
    public long VolumeRemaining { get; }
    public long VolumeTotal { get; }
    public int Duration { get; }
    public DateTimeOffset IssuedAt { get; }
    public long LocationId { get; }
    public string Range { get; }

    public OrderDetailRow(OrderDetailDto dto)
    {
        OrderId = dto.OrderId;
        IsBuyOrder = dto.IsBuyOrder;
        Price = dto.Price;
        VolumeRemaining = dto.VolumeRemaining;
        VolumeTotal = dto.VolumeTotal;
        Duration = dto.Duration;
        LocationId = dto.LocationId;
        Range = dto.Range;

        // Parse the ISO 8601 date string from SQLite
        IssuedAt = DateTimeOffset.TryParse(dto.IssuedAt, out var parsed)
            ? parsed
            : DateTimeOffset.MinValue;
    }
}
