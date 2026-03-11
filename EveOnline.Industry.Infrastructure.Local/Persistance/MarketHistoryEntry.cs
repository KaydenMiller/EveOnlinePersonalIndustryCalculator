namespace EveOnline.Industry.Infrastructure.Local.Persistance;

/// <summary>
/// Persisted daily market history entry from ESI.
/// One row per (RegionId, TypeId, EntryDate) combination.
/// </summary>
public class MarketHistoryEntry
{
    public long Id { get; set; }
    public long RegionId { get; set; }
    public long TypeId { get; set; }

    /// <summary>Entry date in YYYY-MM-DD format.</summary>
    public string EntryDate { get; set; } = "";

    public double Average { get; set; }
    public double Highest { get; set; }
    public double Lowest { get; set; }
    public long OrderCount { get; set; }
    public long Volume { get; set; }

    /// <summary>When this entry was fetched from ESI (ISO 8601).</summary>
    public string FetchedAt { get; set; } = "";
}
