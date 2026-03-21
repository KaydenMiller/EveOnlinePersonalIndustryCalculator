using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using EveOnline.Core.Ids;
using EveOnline.Esi.Client;
using EveOnline.Industry.Authentication;
using EveOnline.Industry.Domain.Aggregates.Asset;
using EveOnline.Industry.Domain.Events;
using EveOnline.Industry.Domain.Repositories;
using EveOnline.Industry.Observability;
using EveOnline.Industry.StaticData.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NodaTime;

namespace EveOnline.Industry.Services;

public class AssetSyncService
{
    private readonly EsiClient _esiClient;
    private readonly IAssetRepository _assetRepository;
    private readonly ITokenProvider _tokenProvider;
    private readonly EveOnlineDbContext _sdeDb;
    private readonly ILogger<AssetSyncService> _logger;

    public AssetSyncService(
        EsiClient esiClient,
        IAssetRepository assetRepository,
        ITokenProvider tokenProvider,
        EveOnlineDbContext sdeDb,
        ILogger<AssetSyncService> logger)
    {
        _esiClient = esiClient;
        _assetRepository = assetRepository;
        _tokenProvider = tokenProvider;
        _sdeDb = sdeDb;
        _logger = logger;
    }

    public async Task SyncAllCharactersAsync(
        IEnumerable<CharacterId> characterIds,
        IProgress<(double percent, string status)>? progress = null,
        CancellationToken cancellationToken = default)
    {
        using var span = AppObservability.Tracer.StartActivity("asset.sync_all", ActivityKind.Internal);

        var chars = characterIds.ToList();
        if (chars.Count == 0) return;

        _logger.LogInformation("Starting asset sync for {CharacterCount} character(s)", chars.Count);
        AppObservability.SyncOperationsCounter.Add(1);

        // Preload type names and volumes from SDE
        var typeNames = await Task.Run(() =>
            _sdeDb.InvTypes
                .AsNoTracking()
                .ToDictionary(t => t.TypeId, t => t.TypeName ?? $"Type {t.TypeId}"),
            cancellationToken);

        var packagedVolumes = await Task.Run(() =>
            _sdeDb.InvVolumes
                .AsNoTracking()
                .ToDictionary(v => v.TypeId, v => (double)v.Volume),
            cancellationToken);

        var typeVolumes = await Task.Run(() =>
            _sdeDb.InvTypes
                .AsNoTracking()
                .Where(t => t.Volume != null)
                .ToDictionary(t => t.TypeId, t => (double)t.Volume!),
            cancellationToken);

        var originalActiveChar = _tokenProvider.ActiveCharacterId;

        try
        {
            for (var i = 0; i < chars.Count; i++)
            {
                var characterId = chars[i];
                var charProgress = (double)i / chars.Count * 100;

                progress?.Report((charProgress, $"Syncing assets for character {i + 1}/{chars.Count}..."));

                try
                {
                    _tokenProvider.SetActiveCharacter(characterId);

                    await SyncCharacterAssetsAsync(
                        characterId, typeNames, packagedVolumes, typeVolumes,
                        progress, cancellationToken);
                }
                catch (Exception ex)
                {
                    span?.RecordError(ex);
                    AppObservability.SyncErrorsCounter.Add(1);
                    _logger.LogWarning(ex, "Failed to sync assets for character {CharacterId}", characterId);
                }
            }

            progress?.Report((100, "Asset sync complete"));
        }
        finally
        {
            if (originalActiveChar.HasValue)
                _tokenProvider.SetActiveCharacter(originalActiveChar.Value);
            else
                _tokenProvider.ResetActiveCharacter();
        }
    }

    public async Task SyncCharacterAssetsAsync(
        CharacterId characterId,
        Dictionary<int, string>? typeNames = null,
        Dictionary<int, double>? packagedVolumes = null,
        Dictionary<int, double>? typeVolumes = null,
        IProgress<(double percent, string status)>? progress = null,
        CancellationToken cancellationToken = default)
    {
        using var span = AppObservability.Tracer.StartActivity("asset.sync_character", ActivityKind.Internal);
        span?.SetTag("character.id", characterId.Value);

        _logger.LogInformation("Syncing assets for character {CharacterId}", characterId.Value);

        // Load type data from SDE if not provided
        typeNames ??= await Task.Run(() =>
            _sdeDb.InvTypes
                .AsNoTracking()
                .ToDictionary(t => t.TypeId, t => t.TypeName ?? $"Type {t.TypeId}"),
            cancellationToken);

        packagedVolumes ??= await Task.Run(() =>
            _sdeDb.InvVolumes
                .AsNoTracking()
                .ToDictionary(v => v.TypeId, v => (double)v.Volume),
            cancellationToken);

        typeVolumes ??= await Task.Run(() =>
            _sdeDb.InvTypes
                .AsNoTracking()
                .Where(t => t.Volume != null)
                .ToDictionary(t => t.TypeId, t => (double)t.Volume!),
            cancellationToken);

        // Discover total pages
        var totalPages = await _esiClient.Assets.GetCharacterAssetsTotalPagesAsync(characterId, cancellationToken);
        _logger.LogDebug("Fetching {TotalPages} page(s) of assets for character {CharacterId}", totalPages, characterId.Value);

        // Fetch all pages concurrently with throttling
        var semaphore = new SemaphoreSlim(5);
        var pageTasks = Enumerable.Range(1, totalPages).Select(async page =>
        {
            await semaphore.WaitAsync(cancellationToken);
            try
            {
                return await _esiClient.Assets.GetCharacterAssetsAsync(characterId, page, cancellationToken);
            }
            finally
            {
                semaphore.Release();
            }
        });

        var pageResults = await Task.WhenAll(pageTasks);
        var esiAssets = pageResults.SelectMany(p => p).ToList();

        _logger.LogInformation("Fetched {AssetCount} assets across {PageCount} page(s) for character {CharacterId}",
            esiAssets.Count, totalPages, characterId.Value);

        // Resolve names for singleton items (ships, containers with user-given names)
        var singletonIds = esiAssets
            .Where(a => a.IsSingleton)
            .Select(a => a.ItemId)
            .ToList();

        var resolvedNames = new Dictionary<long, string>();
        if (singletonIds.Count > 0)
        {
            try
            {
                const int batchSize = 1000;
                for (var offset = 0; offset < singletonIds.Count; offset += batchSize)
                {
                    var batch = singletonIds.Skip(offset).Take(batchSize).ToList();
                    var nameResults = await _esiClient.Assets.PostAssetNamesAsync(characterId, batch, cancellationToken);
                    foreach (var nameEntry in nameResults)
                        resolvedNames[nameEntry.ItemId] = nameEntry.Name;
                }

                _logger.LogDebug("Resolved {NameCount} asset names for character {CharacterId}",
                    resolvedNames.Count, characterId.Value);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to resolve asset names for character {CharacterId} — continuing without names", characterId.Value);
            }
        }

        var syncedAt = SystemClock.Instance.GetCurrentInstant();

        var assets = esiAssets.Select(esiAsset =>
        {
            var volume = packagedVolumes.TryGetValue(esiAsset.TypeId, out var pv)
                ? pv
                : typeVolumes.TryGetValue(esiAsset.TypeId, out var tv) ? tv : (double?)null;

            return new CharacterAsset(esiAsset.ItemId)
            {
                ItemId = esiAsset.ItemId,
                CharacterId = characterId,
                TypeId = esiAsset.TypeId,
                LocationId = esiAsset.LocationId,
                LocationFlag = esiAsset.LocationFlag,
                LocationType = esiAsset.LocationType,
                Quantity = esiAsset.Quantity,
                IsSingleton = esiAsset.IsSingleton,
                TypeName = typeNames.GetValueOrDefault(esiAsset.TypeId, $"Type {esiAsset.TypeId}"),
                LocationName = resolvedNames.TryGetValue(esiAsset.ItemId, out var name) ? name : null,
                Volume = volume,
                SyncedAt = syncedAt
            };
        }).ToList();

        await _assetRepository.UpsertAssetsAsync(characterId, assets);

        _logger.LogInformation("Persisted {AssetCount} assets for character {CharacterId}",
            assets.Count, characterId.Value);

        span?.SetTag("asset.count", assets.Count);
    }
}
