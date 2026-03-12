using System.Text.Json.Serialization;

namespace EveOnline.Esi.Client.Endpoints.Industry.Models;

public class EsiIndustryJob
{
    [JsonPropertyName("job_id")]
    public int JobId { get; set; }

    [JsonPropertyName("installer_id")]
    public int InstallerId { get; set; }

    [JsonPropertyName("facility_id")]
    public long FacilityId { get; set; }

    [JsonPropertyName("station_id")]
    public long StationId { get; set; }

    [JsonPropertyName("activity_id")]
    public int ActivityId { get; set; }

    [JsonPropertyName("blueprint_id")]
    public long BlueprintId { get; set; }

    [JsonPropertyName("blueprint_type_id")]
    public int BlueprintTypeId { get; set; }

    [JsonPropertyName("blueprint_location_id")]
    public long BlueprintLocationId { get; set; }

    [JsonPropertyName("output_location_id")]
    public long OutputLocationId { get; set; }

    [JsonPropertyName("runs")]
    public int Runs { get; set; }

    [JsonPropertyName("cost")]
    public double? Cost { get; set; }

    [JsonPropertyName("licensed_runs")]
    public int? LicensedRuns { get; set; }

    [JsonPropertyName("probability")]
    public double? Probability { get; set; }

    [JsonPropertyName("product_type_id")]
    public int? ProductTypeId { get; set; }

    [JsonPropertyName("status")]
    public string Status { get; set; } = "";

    [JsonPropertyName("duration")]
    public int Duration { get; set; }

    [JsonPropertyName("start_date")]
    public string StartDate { get; set; } = "";

    [JsonPropertyName("end_date")]
    public string EndDate { get; set; } = "";

    [JsonPropertyName("pause_date")]
    public string? PauseDate { get; set; }

    [JsonPropertyName("completed_date")]
    public string? CompletedDate { get; set; }

    [JsonPropertyName("completed_character_id")]
    public int? CompletedCharacterId { get; set; }

    [JsonPropertyName("successful_runs")]
    public int? SuccessfulRuns { get; set; }
}
