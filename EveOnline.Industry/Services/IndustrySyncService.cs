using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using EveOnline.Core.Ids;
using EveOnline.Esi.Client;
using EveOnline.Industry.Authentication;
using EveOnline.Industry.Domain.Aggregates;
using EveOnline.Industry.Domain.Repositories;
using EveOnline.Industry.StaticData.Infrastructure;
using Microsoft.EntityFrameworkCore;
using NodaTime;
using NodaTime.Text;
using Serilog;

namespace EveOnline.Industry.Services;

public class IndustrySyncService
{
    private static readonly InstantPattern Iso8601 =
        InstantPattern.CreateWithInvariantCulture("uuuu'-'MM'-'dd'T'HH':'mm':'ss'Z'");

    private readonly EsiClient _esiClient;
    private readonly IIndustryJobRepository _jobRepository;
    private readonly EsiTokenProvider _tokenProvider;
    private readonly EveOnlineDbContext _sdeDb;

    public IndustrySyncService(
        EsiClient esiClient,
        IIndustryJobRepository jobRepository,
        EsiTokenProvider tokenProvider,
        EveOnlineDbContext sdeDb)
    {
        _esiClient = esiClient;
        _jobRepository = jobRepository;
        _tokenProvider = tokenProvider;
        _sdeDb = sdeDb;
    }

    public async Task SyncAllCharactersAsync(
        IEnumerable<CharacterId> characterIds,
        IProgress<(double percent, string status)>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var chars = characterIds.ToList();
        if (chars.Count == 0) return;

        // Preload type names from SDE for denormalization
        var typeNames = await Task.Run(() =>
            _sdeDb.InvTypes
                .AsNoTracking()
                .ToDictionary(t => t.TypeId, t => t.TypeName ?? $"Type {t.TypeId}"),
            cancellationToken);

        // Preload character names
        var characterNames = new Dictionary<CharacterId, string>();

        var originalActiveChar = _tokenProvider.ActiveCharacterId;

        try
        {
            for (var i = 0; i < chars.Count; i++)
            {
                var characterId = chars[i];
                var charProgress = (double)i / chars.Count * 100;

                progress?.Report((charProgress, $"Syncing industry data for character {i + 1}/{chars.Count}..."));

                try
                {
                    // Route ESI token to this character
                    _tokenProvider.SetActiveCharacter(characterId);

                    await SyncCharacterJobsAsync(characterId, typeNames, cancellationToken);
                    await SyncCharacterBlueprintsAsync(characterId, typeNames, cancellationToken);
                }
                catch (Exception ex)
                {
                    Log.Warning(ex, "Failed to sync industry data for character {CharacterId}", characterId);
                }
            }

            progress?.Report((100, "Industry sync complete"));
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

        await _jobRepository.UpsertJobsAsync(jobs);

        Log.Information("Synced {Count} industry jobs for character {CharacterId}",
            jobs.Count, characterId);
    }

    public async Task SyncCharacterBlueprintsAsync(
        CharacterId characterId,
        Dictionary<int, string>? typeNames = null,
        CancellationToken cancellationToken = default)
    {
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

        await _jobRepository.UpsertBlueprintsAsync(characterId, blueprints);

        Log.Information("Synced {Count} blueprints for character {CharacterId}",
            blueprints.Count, characterId);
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
