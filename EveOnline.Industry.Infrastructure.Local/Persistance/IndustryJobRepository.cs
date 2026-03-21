using System.Diagnostics;
using Dapper;
using EveOnline.Core.Ids;
using EveOnline.Industry.Domain.Aggregates;
using EveOnline.Industry.Domain.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using NodaTime;
using NodaTime.Text;

namespace EveOnline.Industry.Infrastructure.Local.Persistance;

public class IndustryJobRepository : IIndustryJobRepository
{
    private static readonly InstantPattern SqliteInstantPattern =
        InstantPattern.CreateWithInvariantCulture("uuuu'-'MM'-'dd' 'HH':'mm':'ss'.'FFFFFFFFF");

    private static string FormatInstant(Instant instant) => SqliteInstantPattern.Format(instant);

    private static Instant ParseInstant(string s) => SqliteInstantPattern.Parse(s).Value;

    private readonly string _connectionString;
    private readonly ILogger<IndustryJobRepository> _logger;

    public IndustryJobRepository(LocalDbConnectionString connectionString, ILogger<IndustryJobRepository> logger)
    {
        _connectionString = connectionString.Value;
        _logger = logger;
    }

    public async Task<List<IndustryJob>> GetAllJobsAsync(CharacterId? characterId = null)
    {
        using var span = InfraObservability.Tracer.StartActivity("db.industry_job.get_all", ActivityKind.Internal);
        _logger.LogDebug("Getting all industry jobs");
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var sql = characterId.HasValue
            ? "SELECT * FROM industry_jobs WHERE installer_id = @CharacterId ORDER BY end_date DESC"
            : "SELECT * FROM industry_jobs ORDER BY end_date DESC";

        var rows = await connection.QueryAsync<IndustryJobRow>(sql,
            characterId.HasValue ? new { CharacterId = (long)characterId.Value } : null);

        return rows.Select(MapFromRow).ToList();
    }

    public async Task<List<IndustryJob>> GetActiveJobsAsync(CharacterId? characterId = null)
    {
        using var span = InfraObservability.Tracer.StartActivity("db.industry_job.get_active", ActivityKind.Internal);
        _logger.LogDebug("Getting active industry jobs");
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var sql = characterId.HasValue
            ? "SELECT * FROM industry_jobs WHERE status = 0 AND installer_id = @CharacterId ORDER BY end_date ASC"
            : "SELECT * FROM industry_jobs WHERE status = 0 ORDER BY end_date ASC";

        var rows = await connection.QueryAsync<IndustryJobRow>(sql,
            characterId.HasValue ? new { CharacterId = (long)characterId.Value } : null);

        return rows.Select(MapFromRow).ToList();
    }

    public async Task UpsertJobsAsync(List<IndustryJob> jobs)
    {
        using var span = InfraObservability.Tracer.StartActivity("db.industry_job.upsert", ActivityKind.Internal);
        span?.SetTag("job.count", jobs.Count);
        _logger.LogInformation("Upserting {JobCount} industry jobs", jobs.Count);
        if (jobs.Count == 0) return;

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        const string sql = """
            INSERT INTO industry_jobs (
                job_id, installer_id, facility_id, station_id, activity_id,
                blueprint_id, blueprint_type_id, output_location_id, runs, cost,
                licensed_runs, probability, product_type_id, status, duration,
                start_date, end_date, pause_date, completed_date, completed_character_id,
                successful_runs, blueprint_type_name, product_type_name, installer_name
            ) VALUES (
                @JobId, @InstallerId, @FacilityId, @StationId, @ActivityId,
                @BlueprintId, @BlueprintTypeId, @OutputLocationId, @Runs, @Cost,
                @LicensedRuns, @Probability, @ProductTypeId, @Status, @Duration,
                @StartDate, @EndDate, @PauseDate, @CompletedDate, @CompletedCharacterId,
                @SuccessfulRuns, @BlueprintTypeName, @ProductTypeName, @InstallerName
            )
            ON CONFLICT(job_id) DO UPDATE SET
                status = excluded.status,
                completed_date = excluded.completed_date,
                completed_character_id = excluded.completed_character_id,
                successful_runs = excluded.successful_runs,
                product_type_name = excluded.product_type_name,
                blueprint_type_name = excluded.blueprint_type_name,
                installer_name = excluded.installer_name
            """;

        foreach (var job in jobs)
        {
            await connection.ExecuteAsync(sql, new
            {
                job.JobId,
                InstallerId = (long)job.InstallerId,
                job.FacilityId,
                job.StationId,
                ActivityId = (int)job.ActivityType,
                job.BlueprintId,
                job.BlueprintTypeId,
                job.OutputLocationId,
                job.Runs,
                job.Cost,
                job.LicensedRuns,
                job.Probability,
                job.ProductTypeId,
                Status = (int)job.Status,
                Duration = job.DurationSeconds,
                StartDate = FormatInstant(job.StartDate),
                EndDate = FormatInstant(job.EndDate),
                PauseDate = job.PauseDate.HasValue ? FormatInstant(job.PauseDate.Value) : null,
                CompletedDate = job.CompletedDate.HasValue ? FormatInstant(job.CompletedDate.Value) : null,
                job.CompletedCharacterId,
                job.SuccessfulRuns,
                job.BlueprintTypeName,
                job.ProductTypeName,
                job.InstallerName
            }, transaction);
        }

        await transaction.CommitAsync();
    }

    public async Task DeleteJobsForCharacterAsync(CharacterId characterId)
    {
        using var span = InfraObservability.Tracer.StartActivity("db.industry_job.delete_for_character", ActivityKind.Internal);
        span?.SetTag("character.id", characterId.Value);
        _logger.LogInformation("Deleting industry jobs for character {CharacterId}", characterId.Value);
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        await connection.ExecuteAsync(
            "DELETE FROM industry_jobs WHERE installer_id = @CharacterId",
            new { CharacterId = (long)characterId });
    }

    public async Task<List<CharacterBlueprint>> GetBlueprintsAsync(CharacterId? characterId = null)
    {
        using var span = InfraObservability.Tracer.StartActivity("db.blueprint.get_all", ActivityKind.Internal);
        _logger.LogDebug("Getting blueprints");
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var sql = characterId.HasValue
            ? "SELECT * FROM character_blueprints WHERE character_id = @CharacterId ORDER BY type_name ASC"
            : "SELECT * FROM character_blueprints ORDER BY type_name ASC";

        var rows = await connection.QueryAsync<CharacterBlueprintRow>(sql,
            characterId.HasValue ? new { CharacterId = (long)characterId.Value } : null);

        return rows.Select(MapBlueprintFromRow).ToList();
    }

    public async Task UpsertBlueprintsAsync(CharacterId characterId, List<CharacterBlueprint> blueprints)
    {
        using var span = InfraObservability.Tracer.StartActivity("db.blueprint.upsert", ActivityKind.Internal);
        span?.SetTag("character.id", characterId.Value);
        span?.SetTag("blueprint.count", blueprints.Count);
        _logger.LogInformation("Upserting {BlueprintCount} blueprints for character {CharacterId}", blueprints.Count, characterId.Value);
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        // Delete existing blueprints for this character and replace
        await connection.ExecuteAsync(
            "DELETE FROM character_blueprints WHERE character_id = @CharacterId",
            new { CharacterId = (long)characterId }, transaction);

        if (blueprints.Count > 0)
        {
            const string sql = """
                INSERT INTO character_blueprints (
                    item_id, character_id, type_id, type_name, location_id,
                    location_flag, material_efficiency, time_efficiency, blueprint_type, runs
                ) VALUES (
                    @ItemId, @CharacterId, @TypeId, @TypeName, @LocationId,
                    @LocationFlag, @MaterialEfficiency, @TimeEfficiency, @BlueprintType, @Runs
                )
                """;

            foreach (var bp in blueprints)
            {
                await connection.ExecuteAsync(sql, new
                {
                    bp.ItemId,
                    CharacterId = (long)bp.CharacterId,
                    bp.TypeId,
                    bp.TypeName,
                    bp.LocationId,
                    bp.LocationFlag,
                    bp.MaterialEfficiency,
                    bp.TimeEfficiency,
                    BlueprintType = (int)bp.BlueprintType,
                    bp.Runs
                }, transaction);
            }
        }

        await transaction.CommitAsync();
    }

    private static IndustryJob MapFromRow(IndustryJobRow row)
    {
        var job = new IndustryJob(row.job_id)
        {
            JobId = row.job_id,
            InstallerId = (CharacterId)row.installer_id,
            FacilityId = row.facility_id,
            StationId = row.station_id,
            ActivityType = (IndustryActivityType)row.activity_id,
            BlueprintId = row.blueprint_id,
            BlueprintTypeId = row.blueprint_type_id,
            OutputLocationId = row.output_location_id,
            Runs = row.runs,
            Cost = row.cost,
            LicensedRuns = row.licensed_runs,
            Probability = row.probability,
            ProductTypeId = row.product_type_id,
            Status = (IndustryJobStatus)row.status,
            DurationSeconds = row.duration,
            StartDate = ParseInstant(row.start_date),
            EndDate = ParseInstant(row.end_date),
            PauseDate = row.pause_date is not null ? ParseInstant(row.pause_date) : null,
            CompletedDate = row.completed_date is not null ? ParseInstant(row.completed_date) : null,
            CompletedCharacterId = row.completed_character_id,
            SuccessfulRuns = row.successful_runs,
            BlueprintTypeName = row.blueprint_type_name ?? "",
            ProductTypeName = row.product_type_name ?? "",
            InstallerName = row.installer_name ?? ""
        };
        return job;
    }

    private static CharacterBlueprint MapBlueprintFromRow(CharacterBlueprintRow row)
    {
        return new CharacterBlueprint(row.item_id)
        {
            ItemId = row.item_id,
            CharacterId = (CharacterId)row.character_id,
            TypeId = row.type_id,
            TypeName = row.type_name ?? "",
            LocationId = row.location_id,
            LocationFlag = row.location_flag ?? "",
            MaterialEfficiency = row.material_efficiency,
            TimeEfficiency = row.time_efficiency,
            BlueprintType = (BlueprintType)row.blueprint_type,
            Runs = row.runs
        };
    }

    // Dapper row DTOs — property names match SQL column names exactly
    private class IndustryJobRow
    {
        public int job_id { get; set; }
        public long installer_id { get; set; }
        public long facility_id { get; set; }
        public long station_id { get; set; }
        public int activity_id { get; set; }
        public long blueprint_id { get; set; }
        public int blueprint_type_id { get; set; }
        public long output_location_id { get; set; }
        public int runs { get; set; }
        public double? cost { get; set; }
        public int? licensed_runs { get; set; }
        public double? probability { get; set; }
        public int? product_type_id { get; set; }
        public int status { get; set; }
        public int duration { get; set; }
        public string start_date { get; set; } = "";
        public string end_date { get; set; } = "";
        public string? pause_date { get; set; }
        public string? completed_date { get; set; }
        public int? completed_character_id { get; set; }
        public int? successful_runs { get; set; }
        public string? blueprint_type_name { get; set; }
        public string? product_type_name { get; set; }
        public string? installer_name { get; set; }
    }

    private class CharacterBlueprintRow
    {
        public long item_id { get; set; }
        public long character_id { get; set; }
        public int type_id { get; set; }
        public string? type_name { get; set; }
        public long location_id { get; set; }
        public string? location_flag { get; set; }
        public int material_efficiency { get; set; }
        public int time_efficiency { get; set; }
        public int blueprint_type { get; set; }
        public int runs { get; set; }
    }
}
