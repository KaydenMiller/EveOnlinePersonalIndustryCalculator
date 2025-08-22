using System.Text.Json.Serialization;

namespace EveOnline.Esi.Client.Endpoints.Market.Models;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum OrderType
{
    [JsonStringEnumMemberName("buy")]
    Buy,
    [JsonStringEnumMemberName("sell")]
    Sell,
    [JsonStringEnumMemberName("all")]
    All
}