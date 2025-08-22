using System.Text.Json.Serialization;
using EveOnline.Esi.Core.Ids;

namespace EveOnline.Esi.Client.Endpoints.Industry.Models;

public class IndustryFacility
{
    /// <summary>
    /// ID of the facility
    /// </summary>
    [JsonPropertyName("facility_id")]
    public FacilityId FacilityId { get; set; }
    
    /// <summary>
    /// Owner of the facility
    /// </summary>
    [JsonPropertyName("owner_id")]
    public OwnerId OwnerId { get; set; }
    
    /// <summary>
    /// Region ID where the facility is located
    /// </summary>
    [JsonPropertyName("region_id")]
    public RegionId RegionId { get; set; }
    
    /// <summary>
    /// Solar system ID where the facility is located
    /// </summary>
    [JsonPropertyName("solar_system_id")]
    public SolarSystemId SolarSystemId { get; set; }
    
    /// <summary>
    /// Tax imposed by the facility
    /// </summary>
    [JsonPropertyName("tax")]
    public double Tax { get; set; }
    
    /// <summary>
    /// Type ID of the facility
    /// </summary>
    [JsonPropertyName("type_id")]
    public MarketGroupId MarketGroupId { get; set; }
}