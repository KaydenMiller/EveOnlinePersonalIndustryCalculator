using System.Text.Json.Serialization;
using EveOnline.Esi.Core.Ids;
using NodaTime;

namespace EveOnline.Esi.Client.Endpoints.Market.Models;

public class MarketOrder
{
    /// <summary>
    /// Number of days for which order is valid (starting from the issued date).
    /// An order expires at time issued + duration
    /// </summary>
    [JsonPropertyName("duration")]
    public Duration Duration { get; set; }

    /// <summary>
    /// True if the order is a bid (buy) order
    /// </summary>
    [JsonPropertyName("is_buy_order")]
    public bool IsBuyOrder { get; set; }

    /// <summary>
    /// Date and time when this order was issued
    /// </summary>
    [JsonPropertyName("issued")]
    public Instant IssuedAtDate { get; set; }

    /// <summary>
    /// ID of the location where order was placed
    /// </summary>
    [JsonPropertyName("location_id")]
    public LocationId LocationId { get; set; }

    /// <summary>
    /// For buy orders, the minimum quantity that will be accepted in a matching sell order
    /// </summary>
    [JsonPropertyName("min_volume")]
    public long MinVolume { get; set; }

    /// <summary>
    /// Unique order ID
    /// </summary>
    [JsonPropertyName("order_id")]
    public OrderId OrderId { get; set; }

    /// <summary>
    /// Cost per unit for this order
    /// </summary>
    [JsonPropertyName("price")]
    public double PerUnitPrice { get; set; }

    /// <summary>
    /// Valid order range, numbers are ranges in jumps
    /// </summary>
    [JsonPropertyName("range")]
    public ActionRange Range { get; set; }

    /// <summary>
    /// The type ID of the item transacted in this order
    /// </summary>
    [JsonPropertyName("type_id")]
    public MarketGroupId MarketGroupId { get; set; }

    /// <summary>
    /// Quantity of items still required or offered
    /// </summary>
    [JsonPropertyName("volume_remain")]
    public long VolumeRemaining { get; set; }

    /// <summary>
    /// Quantity of items required or offered at time order was placed
    /// </summary>
    [JsonPropertyName("volume_total")]
    public long VolumeTotal { get; set; }
}