using System.Text.Json.Serialization;

namespace EveOnline.Esi.Client.Endpoints.Market.Models;

[JsonConverter(typeof(JsonStringEnumConverter<ActionRange>))]
public enum ActionRange
{
    [JsonStringEnumMemberName("station")]
    Station,
    [JsonStringEnumMemberName("region")]
    Region,
    [JsonStringEnumMemberName("solarsystem")]
    SolarSystem,
    [JsonStringEnumMemberName("1")]
    Jump1,
    [JsonStringEnumMemberName("2")]
    Jump2,
    [JsonStringEnumMemberName("3")]
    Jump3,
    [JsonStringEnumMemberName("4")]
    Jump4,
    [JsonStringEnumMemberName("5")]
    Jump5,
    [JsonStringEnumMemberName("10")]
    Jump10,
    [JsonStringEnumMemberName("20")]
    Jump20,
    [JsonStringEnumMemberName("30")]
    Jump30,
    [JsonStringEnumMemberName("40")]
    Jump40
}