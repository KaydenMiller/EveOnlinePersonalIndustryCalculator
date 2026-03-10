namespace EveOnline.Industry.Infrastructure.Local.Persistance;

/// <summary>
/// Flat DTO returned from the order detail query for a specific item type.
/// </summary>
public class OrderDetailDto
{
    public long OrderId { get; set; }
    public bool IsBuyOrder { get; set; }
    public double Price { get; set; }
    public long VolumeRemaining { get; set; }
    public long VolumeTotal { get; set; }
    public int Duration { get; set; }
    public string IssuedAt { get; set; } = "";
    public long LocationId { get; set; }
    public string Range { get; set; } = "";
}
