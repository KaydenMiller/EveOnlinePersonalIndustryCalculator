using System.Text.Json.Serialization;
using NodaTime;

namespace EveOnline.Esi.Client.Endpoints.Market.Models;

public class HistoricalMarketStatistic
{
    [JsonPropertyName("average")]
    public double Average { get; set; }
    
    /// <summary>
    /// The date of this historical statistic entry
    /// </summary>
    [JsonPropertyName("date")]
    public Instant EntryDate { get; set; }

    [JsonPropertyName("highest")]
    public double Highest { get; set; }

    [JsonPropertyName("lowest")]
    public double Lowest { get; set; }

    /// <summary>
    /// Total number of orders happened that day
    /// </summary>
    [JsonPropertyName("order_count")]
    public long OrderCount { get; set; }
    
    // TODO: Is this the volume that was traded or is that OrderCount
    [JsonPropertyName("volume")]
    public long Volume { get; set; }
}