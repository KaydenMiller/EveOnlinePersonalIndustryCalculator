using System.ComponentModel.DataAnnotations.Schema;
using EveOnline.Core.Ids;
using NodaTime;

namespace EveOnline.Industry.Domain.Aggregates;

public enum IndustryJobStatus
{
    Active,
    Cancelled,
    Delivered,
    Paused,
    Ready,
    Reverted
}

public enum IndustryActivityType
{
    Manufacturing = 1,
    ResearchTE = 3,
    ResearchME = 4,
    Copying = 5,
    Invention = 8,
    Reaction = 11
}

[Table("industry_jobs")]
public class IndustryJob : Entity<int>
{
    [Column("job_id")]
    public int JobId { get; set; }

    [Column("installer_id")]
    public CharacterId InstallerId { get; set; }

    [Column("facility_id")]
    public long FacilityId { get; set; }

    [Column("station_id")]
    public long StationId { get; set; }

    [Column("activity_id")]
    public IndustryActivityType ActivityType { get; set; }

    [Column("blueprint_id")]
    public long BlueprintId { get; set; }

    [Column("blueprint_type_id")]
    public int BlueprintTypeId { get; set; }

    [Column("output_location_id")]
    public long OutputLocationId { get; set; }

    [Column("runs")]
    public int Runs { get; set; }

    [Column("cost")]
    public double? Cost { get; set; }

    [Column("licensed_runs")]
    public int? LicensedRuns { get; set; }

    [Column("probability")]
    public double? Probability { get; set; }

    [Column("product_type_id")]
    public int? ProductTypeId { get; set; }

    [Column("status")]
    public IndustryJobStatus Status { get; set; }

    [Column("duration")]
    public int DurationSeconds { get; set; }

    [Column("start_date")]
    public Instant StartDate { get; set; }

    [Column("end_date")]
    public Instant EndDate { get; set; }

    [Column("pause_date")]
    public Instant? PauseDate { get; set; }

    [Column("completed_date")]
    public Instant? CompletedDate { get; set; }

    [Column("completed_character_id")]
    public int? CompletedCharacterId { get; set; }

    [Column("successful_runs")]
    public int? SuccessfulRuns { get; set; }

    // Denormalized display fields (populated from SDE during sync)
    [Column("blueprint_type_name")]
    public string BlueprintTypeName { get; set; } = "";

    [Column("product_type_name")]
    public string ProductTypeName { get; set; } = "";

    [Column("installer_name")]
    public string InstallerName { get; set; } = "";

    public IndustryJob()
    {
    }

    public IndustryJob(int jobId) : base(jobId)
    {
        JobId = jobId;
    }

    public double GetProgressPercent(Instant now)
    {
        if (Status != IndustryJobStatus.Active)
            return Status == IndustryJobStatus.Delivered || Status == IndustryJobStatus.Ready ? 100.0 : 0.0;

        if (DurationSeconds <= 0)
            return 100.0;

        var elapsed = (now - StartDate).TotalSeconds;
        var progress = elapsed / DurationSeconds * 100.0;
        return Math.Clamp(progress, 0.0, 100.0);
    }

    public Duration GetRemainingTime(Instant now)
    {
        if (Status != IndustryJobStatus.Active)
            return Duration.Zero;

        var remaining = EndDate - now;
        return remaining > Duration.Zero ? remaining : Duration.Zero;
    }

    public string GetRemainingTimeFormatted(Instant now)
    {
        var remaining = GetRemainingTime(now);

        if (remaining == Duration.Zero)
            return "Complete";

        var totalHours = (int)remaining.TotalHours;
        var minutes = remaining.Minutes;
        var seconds = remaining.Seconds;

        if (totalHours >= 24)
        {
            var days = totalHours / 24;
            var hours = totalHours % 24;
            return $"{days}d {hours}h {minutes}m";
        }

        if (totalHours > 0)
            return $"{totalHours}h {minutes}m {seconds}s";

        if (minutes > 0)
            return $"{minutes}m {seconds}s";

        return $"{seconds}s";
    }

    public string GetActivityDisplayName()
    {
        return ActivityType switch
        {
            IndustryActivityType.Manufacturing => "Manufacturing",
            IndustryActivityType.ResearchTE => "TE Research",
            IndustryActivityType.ResearchME => "ME Research",
            IndustryActivityType.Copying => "Copying",
            IndustryActivityType.Invention => "Invention",
            IndustryActivityType.Reaction => "Reaction",
            _ => $"Activity {(int)ActivityType}"
        };
    }

    public static IndustryJobStatus ParseStatus(string status)
    {
        return status.ToLowerInvariant() switch
        {
            "active" => IndustryJobStatus.Active,
            "cancelled" => IndustryJobStatus.Cancelled,
            "delivered" => IndustryJobStatus.Delivered,
            "paused" => IndustryJobStatus.Paused,
            "ready" => IndustryJobStatus.Ready,
            "reverted" => IndustryJobStatus.Reverted,
            _ => IndustryJobStatus.Active
        };
    }
}
