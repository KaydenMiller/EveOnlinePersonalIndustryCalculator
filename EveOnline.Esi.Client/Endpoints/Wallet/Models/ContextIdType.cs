using System.Text.Json.Serialization;

namespace EveOnline.Esi.Client.Endpoints.Wallet.Models;

[JsonConverter(typeof(JsonStringEnumConverter<ContextIdType>))]
public enum ContextIdType
{
    [JsonStringEnumMemberName("structure_id")]
    StructureId,
    [JsonStringEnumMemberName("station_id")]
    StationId,
    [JsonStringEnumMemberName("market_transaction_id")]
    MarketTransactionId,
    [JsonStringEnumMemberName("character_id")]
    CharacterId,
    [JsonStringEnumMemberName("corporation_id")]
    CorporationId,
    [JsonStringEnumMemberName("alliance_id")]
    AllianceId,
    [JsonStringEnumMemberName("eve_system")]
    EveSystem,
    [JsonStringEnumMemberName("industry_job_id")]
    IndustryJobId,
    [JsonStringEnumMemberName("contract_id")]
    ContractId,
    [JsonStringEnumMemberName("planet_id")]
    PlanetId,
    [JsonStringEnumMemberName("system_id")]
    SystemId,
    [JsonStringEnumMemberName("type_id")]
    MarketGroupId,
}

















































































































































