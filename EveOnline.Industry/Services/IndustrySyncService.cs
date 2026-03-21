using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using EveOnline.Core.Ids;
using EveOnline.Esi.Client;
using EveOnline.Industry.Authentication;
using EveOnline.Industry.Domain.Aggregates;
using EveOnline.Industry.Domain.Repositories;
using EveOnline.Industry.Observability;
using EveOnline.Industry.StaticData.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NodaTime;
using NodaTime.Text;

namespace EveOnline.Industry.Services;

public class IndustrySyncService
{
    private static readonly InstantPattern Iso8601 =
        InstantPattern.CreateWithInvariantCulture("uuuu'-'MM'-'dd'T'HH':'mm':'ss'Z'");

    private readonly EsiClient _esiClient;
    private readonly IIndustryJobRepository _jobRepository;
    private readonly ISkillRepository _skillRepository;
    private readonly ITokenProvider _tokenProvider;
    private readonly EveOnlineDbContext _sdeDb;
    private readonly ILogger<IndustrySyncService> _logger;

    public IndustrySyncService(
        EsiClient esiClient,
        IIndustryJobRepository jobRepository,
        ISkillRepository skillRepository,
        ITokenProvider tokenProvider,
        EveOnlineDbContext sdeDb,
        ILogger<IndustrySyncService> logger)
    {
        _esiClient = esiClient;
        _jobRepository = jobRepository;
        _skillRepository = skillRepository;
        _tokenProvider = tokenProvider;
        _sdeDb = sdeDb;
        _logger = logger;
    }

    public async Task SyncAllCharactersAsync(
        IEnumerable<CharacterId> characterIds,
        IProgress<(double percent, string status)>? progress = null,
        CancellationToken cancellationToken = default)
    {
        using var span = AppObservability.Tracer.StartActivity("industry.sync_all", ActivityKind.Internal);

        var chars = characterIds.ToList();
        if (chars.Count == 0)
        {
            _logger.LogInformation("Industry sync skipped — no characters to sync");
            return;
        }

        span?.SetTag("character.count", chars.Count);
        _logger.LogInformation("Starting industry sync for {CharacterCount} character(s)", chars.Count);
        AppObservability.SyncOperationsCounter.Add(1);

        // Preload type names from SDE for denormalization
        _logger.LogDebug("Preloading SDE type names for denormalization");
        var typeNames = await Task.Run(() =>
            _sdeDb.InvTypes
                .AsNoTracking()
                .ToDictionary(t => t.TypeId, t => t.TypeName ?? $"Type {t.TypeId}"),
            cancellationToken);

        // Preload skill group info from SDE (categoryID = 16 is Skills)
        _logger.LogDebug("Preloading SDE skill groups");
        var skillGroups = await Task.Run(() =>
            (from t in _sdeDb.InvTypes.AsNoTracking()
             join g in _sdeDb.InvGroups.AsNoTracking() on t.GroupId equals g.GroupId
             where g.CategoryId == 16
             select new { t.TypeId, g.GroupId, GroupName = g.GroupName ?? $"Group {g.GroupId}" })
            .ToDictionary(x => x.TypeId, x => (x.GroupId, x.GroupName)),
            cancellationToken);

        var originalActiveChar = _tokenProvider.ActiveCharacterId;
        var succeeded = 0;
        var failed = 0;

        try
        {
            for (var i = 0; i < chars.Count; i++)
            {
                var characterId = chars[i];
                var charProgress = (double)i / chars.Count * 100;

                progress?.Report((charProgress, $"Syncing industry data for character {i + 1}/{chars.Count}..."));

                using var charScope = _logger.BeginScope(new Dictionary<string, object>
                {
                    ["CharacterId"] = characterId.Value,
                    ["CharacterIndex"] = i + 1,
                    ["CharacterTotal"] = chars.Count
                });

                _logger.LogInformation("Syncing character {Index}/{Total} ({CharacterId})",
                    i + 1, chars.Count, characterId);

                try
                {
                    // Route ESI token to this character
                    _tokenProvider.SetActiveCharacter(characterId);

                    await SyncCharacterJobsAsync(characterId, typeNames, cancellationToken);
                    await SyncCharacterBlueprintsAsync(characterId, typeNames, cancellationToken);
                    await SyncCharacterSkillsAsync(characterId, typeNames, skillGroups, cancellationToken);

                    succeeded++;
                    _logger.LogInformation("Completed sync for character {CharacterId}", characterId);
                }
                catch (Exception ex)
                {
                    failed++;
                    span?.RecordError(ex);
                    AppObservability.SyncErrorsCounter.Add(1);
                    _logger.LogWarning(ex, "Failed to sync industry data for character {CharacterId}", characterId);
                }
            }

            progress?.Report((100, "Industry sync complete"));
            _logger.LogInformation(
                "Industry sync finished — {Succeeded} succeeded, {Failed} failed out of {Total} character(s)",
                succeeded, failed, chars.Count);
        }
        finally
        {
            // Restore original active character
            if (originalActiveChar.HasValue)
                _tokenProvider.SetActiveCharacter(originalActiveChar.Value);
            else
                _tokenProvider.ResetActiveCharacter();
        }
    }

    public async Task SyncCharacterJobsAsync(
        CharacterId characterId,
        Dictionary<int, string>? typeNames = null,
        CancellationToken cancellationToken = default)
    {
        using var span = AppObservability.Tracer.StartActivity("industry.sync_character_jobs", ActivityKind.Internal);
        span?.SetTag("character.id", characterId.Value);

        _logger.LogDebug("Fetching industry jobs from ESI for character {CharacterId}", characterId);
        var esiJobs = await _esiClient.Industry.GetCharacterIndustryJobsAsync(
            characterId, includeCompleted: true, cancellationToken);

        typeNames ??= await Task.Run(() =>
            _sdeDb.InvTypes
                .AsNoTracking()
                .ToDictionary(t => t.TypeId, t => t.TypeName ?? $"Type {t.TypeId}"),
            cancellationToken);

        var jobs = esiJobs.Select(esiJob =>
        {
            var job = new IndustryJob(esiJob.JobId)
            {
                JobId = esiJob.JobId,
                InstallerId = (CharacterId)esiJob.InstallerId,
                FacilityId = esiJob.FacilityId,
                StationId = esiJob.StationId,
                ActivityType = (IndustryActivityType)esiJob.ActivityId,
                BlueprintId = esiJob.BlueprintId,
                BlueprintTypeId = esiJob.BlueprintTypeId,
                OutputLocationId = esiJob.OutputLocationId,
                Runs = esiJob.Runs,
                Cost = esiJob.Cost,
                LicensedRuns = esiJob.LicensedRuns,
                Probability = esiJob.Probability,
                ProductTypeId = esiJob.ProductTypeId,
                Status = IndustryJob.ParseStatus(esiJob.Status),
                DurationSeconds = esiJob.Duration,
                StartDate = ParseEsiDate(esiJob.StartDate),
                EndDate = ParseEsiDate(esiJob.EndDate),
                PauseDate = !string.IsNullOrEmpty(esiJob.PauseDate) ? ParseEsiDate(esiJob.PauseDate) : null,
                CompletedDate = !string.IsNullOrEmpty(esiJob.CompletedDate) ? ParseEsiDate(esiJob.CompletedDate) : null,
                CompletedCharacterId = esiJob.CompletedCharacterId,
                SuccessfulRuns = esiJob.SuccessfulRuns,
                BlueprintTypeName = typeNames.GetValueOrDefault(esiJob.BlueprintTypeId, $"Type {esiJob.BlueprintTypeId}"),
                ProductTypeName = esiJob.ProductTypeId.HasValue
                    ? typeNames.GetValueOrDefault(esiJob.ProductTypeId.Value, $"Type {esiJob.ProductTypeId}")
                    : "",
                InstallerName = "" // Will be resolved if character names are available
            };
            return job;
        }).ToList();

        span?.SetTag("jobs.count", jobs.Count);
        _logger.LogDebug("Upserting {Count} industry jobs for character {CharacterId}", jobs.Count, characterId);
        await _jobRepository.UpsertJobsAsync(jobs);

        _logger.LogInformation("Synced {Count} industry jobs for character {CharacterId}",
            jobs.Count, characterId);
    }

    public async Task SyncCharacterBlueprintsAsync(
        CharacterId characterId,
        Dictionary<int, string>? typeNames = null,
        CancellationToken cancellationToken = default)
    {
        using var span = AppObservability.Tracer.StartActivity("industry.sync_character_blueprints", ActivityKind.Internal);
        span?.SetTag("character.id", characterId.Value);

        _logger.LogDebug("Fetching blueprints from ESI for character {CharacterId}", characterId);
        var esiBlueprints = await _esiClient.Industry.GetCharacterBlueprintsAsync(
            characterId, cancellationToken);

        typeNames ??= await Task.Run(() =>
            _sdeDb.InvTypes
                .AsNoTracking()
                .ToDictionary(t => t.TypeId, t => t.TypeName ?? $"Type {t.TypeId}"),
            cancellationToken);

        var blueprints = esiBlueprints.Select(esiBp => new CharacterBlueprint(esiBp.ItemId)
        {
            ItemId = esiBp.ItemId,
            CharacterId = characterId,
            TypeId = esiBp.TypeId,
            TypeName = typeNames.GetValueOrDefault(esiBp.TypeId, $"Type {esiBp.TypeId}"),
            LocationId = esiBp.LocationId,
            LocationFlag = esiBp.LocationFlag,
            MaterialEfficiency = esiBp.MaterialEfficiency,
            TimeEfficiency = esiBp.TimeEfficiency,
            BlueprintType = CharacterBlueprint.ParseQuantityToType(esiBp.Quantity),
            Runs = esiBp.Runs
        }).ToList();

        span?.SetTag("blueprints.count", blueprints.Count);
        _logger.LogDebug("Upserting {Count} blueprints for character {CharacterId}", blueprints.Count, characterId);
        await _jobRepository.UpsertBlueprintsAsync(characterId, blueprints);

        _logger.LogInformation("Synced {Count} blueprints for character {CharacterId}",
            blueprints.Count, characterId);
    }

    public async Task SyncCharacterSkillsAsync(
        CharacterId characterId,
        Dictionary<int, string>? typeNames = null,
        Dictionary<int, (int GroupId, string GroupName)>? skillGroups = null,
        CancellationToken cancellationToken = default)
    {
        using var span = AppObservability.Tracer.StartActivity("industry.sync_character_skills", ActivityKind.Internal);
        span?.SetTag("character.id", characterId.Value);

        _logger.LogDebug("Fetching skills from ESI for character {CharacterId}", characterId);
        var esiSkills = await _esiClient.Skills.GetCharacterSkills(characterId);

        typeNames ??= await Task.Run(() =>
            _sdeDb.InvTypes
                .AsNoTracking()
                .ToDictionary(t => t.TypeId, t => t.TypeName ?? $"Type {t.TypeId}"),
            cancellationToken);

        skillGroups ??= await Task.Run(() =>
            (from t in _sdeDb.InvTypes.AsNoTracking()
             join g in _sdeDb.InvGroups.AsNoTracking() on t.GroupId equals g.GroupId
             where g.CategoryId == 16
             select new { t.TypeId, g.GroupId, GroupName = g.GroupName ?? $"Group {g.GroupId}" })
            .ToDictionary(x => x.TypeId, x => (x.GroupId, x.GroupName)),
            cancellationToken);

        var skills = esiSkills.Skills.Select(esiSkill =>
        {
            var skillId = (int)(long)esiSkill.SkillId;
            var (groupId, groupName) = skillGroups.GetValueOrDefault(skillId, (0, "Unknown"));

            return new CharacterSkill
            {
                CharacterId = characterId,
                SkillId = skillId,
                SkillName = typeNames.GetValueOrDefault(skillId, $"Skill {skillId}"),
                GroupName = groupName,
                GroupId = groupId,
                ActiveSkillLevel = (int)esiSkill.ActiveSkillLevel,
                TrainedSkillLevel = (int)esiSkill.TrainedSkillLevel,
                SkillpointsInSkill = esiSkill.SkillPointsInSkill
            };
        }).ToList();

        span?.SetTag("skills.count", skills.Count);
        span?.SetTag("skills.total_skillpoints", esiSkills.TotalSkillPoints);
        _logger.LogDebug("Upserting {Count} skills ({TotalSp} SP) for character {CharacterId}",
            skills.Count, esiSkills.TotalSkillPoints, characterId);
        await _skillRepository.UpsertSkillsAsync(characterId, skills,
            esiSkills.TotalSkillPoints, esiSkills.UnallocatedSkillPoints);

        _logger.LogInformation("Synced {Count} skills ({TotalSp} SP) for character {CharacterId}",
            skills.Count, esiSkills.TotalSkillPoints, characterId);
    }

    private static Instant ParseEsiDate(string dateStr)
    {
        // ESI dates are ISO 8601: "2024-01-15T12:30:00Z"
        var result = Iso8601.Parse(dateStr);
        if (result.Success) return result.Value;

        // Fallback: try DateTimeOffset parsing
        if (DateTimeOffset.TryParse(dateStr, out var dto))
            return Instant.FromDateTimeOffset(dto);

        return SystemClock.Instance.GetCurrentInstant();
    }
}
