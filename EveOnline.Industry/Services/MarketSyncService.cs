using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using EveOnline.Core.Ids;
using EveOnline.Esi.Client;
using EveOnline.Esi.Client.Endpoints.Market.Models;
using EveOnline.Industry.Domain.Aggregates.Market;
using EveOnline.Industry.Domain.Repositories;
using EveOnline.Industry.Observability;
using EveOnline.Industry.StaticData.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EveOnline.Industry.Services;

/// <summary>
/// Orchestrates bulk market data sync from ESI for all known structures.
/// Fetches all pages via cached ESI client methods, builds domain aggregates,
/// and persists them to LocalDB via StructureMarketRepository.
/// </summary>
public sealed class MarketSyncService
{
    private readonly EsiClient _esi;
    private readonly StructureSettingsService _structureSettings;
    private readonly EveOnlineDbContext _sdeDb;
    private readonly IStructureMarketRepository _repository;
    private readonly ILogger<MarketSyncService> _logger;

    /// <summary>
    /// Max concurrent ESI requests during sync. Polly handles 429s with exponential backoff,
    /// so this can be set higher. Polly's concurrency limiter (25) is set above this value
    /// to keep MarketSyncService as the binding constraint.
    /// </summary>
    private static readonly SemaphoreSlim ConcurrencyLimiter = new(20, 20);

    /// <summary>
    /// Raised when a sync operation completes successfully.
    /// </summary>
    public event Action? SyncCompleted;

    public async Task<bool> IsSyncedAsync(StructureId structureId) =>
        await _repository.HasData(structureId);

    public MarketSyncService(
        EsiClient esi,
        StructureSettingsService structureSettings,
        EveOnlineDbContext sdeDb,
        IStructureMarketRepository repository,
        ILogger<MarketSyncService> logger)
    {
        _esi = esi;
        _structureSettings = structureSettings;
        _sdeDb = sdeDb;
        _repository = repository;
        _logger = logger;
    }

    /// <summary>
    /// Resolves any market_items stored with "Unknown (typeId)" names by querying ESI.
    /// Safe to call on every startup — no-ops quickly if nothing is unknown.
    /// </summary>
    public async Task ResolveUnknownTypesAsync()
    {
        using var span = AppObservability.Tracer.StartActivity("market.resolve_unknown_types", ActivityKind.Internal);

        var unknownTypeIds = await Task.Run(() => _repository.GetUnknownTypeIdsAsync());

        if (unknownTypeIds.Count == 0) return;

        _logger.LogInformation("Resolving {Count} unknown type(s) via ESI", unknownTypeIds.Count);

        // Preload SDE market groups for category path resolution
        var marketGroups = await _sdeDb.InvMarketGroups
            .AsNoTracking()
            .ToDictionaryAsync(g => g.MarketGroupId);
        var pathCache = new Dictionary<int, string[]>();

        foreach (var typeId in unknownTypeIds)
        {
            try
            {
                var esiType = await _esi.Universe.GetTypeInfoAsync(typeId);

                string categoryPath;
                if (esiType.MarketGroupId.HasValue)
                {
                    var segments = GetPathSegments(esiType.MarketGroupId.Value, marketGroups, pathCache);
                    categoryPath = string.Join("|", segments);
                }
                else
                {
                    categoryPath = "Unknown";
                }

                await Task.Run(() => _repository.UpdateTypeInfoAsync(typeId, esiType.Name, categoryPath, esiType.PackagedVolume ?? esiType.Volume));

                _logger.LogInformation("Resolved type {TypeId} → {Name}", typeId, esiType.Name);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to resolve type {TypeId} from ESI", typeId);
            }
        }
    }

    /// <summary>
    /// Syncs all market data for all known structures.
    /// Fetches every page via cached ESI methods, builds aggregates, and persists to DB.
    /// </summary>
    public async Task SyncAllAsync(
        IProgress<(double percent, string status)>? progress = null,
        CancellationToken cancellationToken = default)
    {
        using var span = AppObservability.Tracer.StartActivity("market.sync_all", ActivityKind.Internal);

        var structures = _structureSettings.Structures.ToList();

        if (structures.Count == 0)
        {
            _logger.LogWarning("No known structures configured; skipping sync");
            return;
        }

        _logger.LogInformation("Starting market sync for {Count} structure(s)", structures.Count);
        AppObservability.SyncOperationsCounter.Add(1);

        // Preload SDE lookup data
        progress?.Report((0, "Loading SDE data..."));
        var marketGroups = await _sdeDb.InvMarketGroups
            .AsNoTracking()
            .ToDictionaryAsync(g => g.MarketGroupId, cancellationToken);
        var pathCache = new Dictionary<int, string[]>();

        // Phase 1: Discover total pages for all structures
        progress?.Report((2, "Discovering page counts..."));
        var structurePageCounts = new List<(KnownStructure structure, int totalPages)>();
        foreach (var structure in structures)
        {
            cancellationToken.ThrowIfCancellationRequested();
            int totalPages;
            if (structure.LocationType == MarketLocationType.NpcStation)
            {
                totalPages = await _esi.Market.GetRegionOrdersTotalPages(structure.RegionId, OrderType.All);
            }
            else
            {
                totalPages = await _esi.Market.GetStructureOrdersTotalPages(structure.StructureId);
            }

            structurePageCounts.Add((structure, totalPages));
            _logger.LogInformation("{StructureName} has {TotalPages} page(s) of orders",
                structure.Name, totalPages);
        }

        var grandTotalPages = structurePageCounts.Sum(s => s.totalPages);
        var pagesFetched = 0;

        // Phase 2: Fetch and persist each structure
        // Progress budget: 5% discovery (done), 75% fetching pages, 20% persisting
        const double fetchStart = 5.0;
        const double fetchBudget = 75.0;
        const double saveStart = 80.0;
        const double saveBudget = 20.0;

        var structureIndex = 0;
        foreach (var (structure, totalPages) in structurePageCounts)
        {
            cancellationToken.ThrowIfCancellationRequested();

            _logger.LogInformation("Syncing market data for {StructureName} ({StructureId})",
                structure.Name, structure.StructureId.Value);

            try
            {
                // Fetch all pages with per-page progress
                var allOrders = await FetchAllOrdersForStructureAsync(
                    structure, totalPages, (pagesCompleted) =>
                    {
                        var fetched = pagesFetched + pagesCompleted;
                        var fetchPercent = grandTotalPages > 0
                            ? fetchStart + fetchBudget * fetched / grandTotalPages
                            : fetchStart;
                        progress?.Report((fetchPercent,
                            $"Fetching {structure.Name}: page {pagesCompleted}/{totalPages}"));
                    },
                    cancellationToken);

                pagesFetched += totalPages;

                // Resolve type info from SDE
                var typeIds = allOrders
                    .Select(o => (int)o.EsiTypeId.Value)
                    .Distinct()
                    .ToList();

                var rawTypes = await _sdeDb.InvTypes
                    .AsNoTracking()
                    .Where(t => typeIds.Contains(t.TypeId))
                    .Select(t => new { t.TypeId, t.TypeName, t.MarketGroupId, t.Volume })
                    .ToDictionaryAsync(t => t.TypeId, cancellationToken);

                // Packaged volumes override unpackaged for ships etc.
                var packagedVolumes = await _sdeDb.InvVolumes
                    .AsNoTracking()
                    .Where(v => typeIds.Contains(v.TypeId))
                    .ToDictionaryAsync(v => v.TypeId, v => (double)v.Volume, cancellationToken);

                var typeInfos = rawTypes.ToDictionary(
                    kvp => kvp.Key,
                    kvp => new
                    {
                        kvp.Value.TypeId,
                        kvp.Value.TypeName,
                        kvp.Value.MarketGroupId,
                        Volume = packagedVolumes.TryGetValue(kvp.Key, out var pv) ? (double?)pv : kvp.Value.Volume
                    });

                // Resolve any types missing from SDE via ESI
                var missingTypeIds = typeIds.Where(id => !typeInfos.ContainsKey(id)).ToList();
                if (missingTypeIds.Count > 0)
                {
                    _logger.LogInformation("{Count} type(s) not found in SDE, resolving via ESI", missingTypeIds.Count);
                    foreach (var missingId in missingTypeIds)
                    {
                        try
                        {
                            var esiType = await _esi.Universe.GetTypeInfoAsync(missingId);
                            typeInfos[missingId] = new
                            {
                                TypeId = esiType.TypeId,
                                TypeName = (string?)esiType.Name,
                                MarketGroupId = esiType.MarketGroupId,
                                Volume = esiType.PackagedVolume ?? esiType.Volume
                            };
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Failed to resolve type {TypeId} from ESI", missingId);
                        }
                    }
                }

                // Build domain aggregate
                var market = new StructureMarket(structure.StructureId, structure.Name);

                foreach (var order in allOrders)
                {
                    var typeId = (int)order.EsiTypeId.Value;
                    var info = typeInfos.GetValueOrDefault(typeId);
                    var typeName = info?.TypeName ?? $"Unknown ({typeId})";
                    var mgId = info?.MarketGroupId;
                    var volume = info?.Volume;
                    var pathSegments = mgId.HasValue
                        ? GetPathSegments(mgId.Value, marketGroups, pathCache)
                        : ["Unknown"];

                    var orderInfo = new OrderInfo(
                        orderId: order.OrderId.Value,
                        isBuyOrder: order.IsBuyOrder,
                        price: order.PerUnitPrice,
                        volumeRemaining: order.VolumeRemaining,
                        volumeTotal: order.VolumeTotal,
                        duration: order.Duration,
                        issuedAt: order.IssuedAtDate,
                        locationId: order.LocationId.Value,
                        range: order.Range.ToString());

                    market.AddOrder(typeId, typeName, pathSegments, orderInfo, volume);
                }

                market.MarkSynced();

                // Persist to database with per-batch progress
                var structureSaveStart = saveStart + saveBudget * structureIndex / structures.Count;
                var structureSaveBudget = saveBudget / structures.Count;

                var saveProgress = new Progress<(int completed, int total)>(p =>
                {
                    var pct = structureSaveStart + structureSaveBudget * p.completed / p.total;
                    progress?.Report((pct,
                        $"Saving {structure.Name}: {p.completed}/{p.total} items..."));
                });

                // Run on thread pool — SQLite async is synchronous under the hood,
                // which blocks the UI thread and prevents Progress<T> callbacks from processing.
                await Task.Run(() => _repository.ReplaceAsync(market, saveProgress));

                // Dispatch and clear domain events
                foreach (var domainEvent in market.DomainEvents)
                {
                    _logger.LogDebug("Domain event: {EventType}", domainEvent.GetType().Name);
                }
                market.ClearDomainEvents();

                _logger.LogInformation(
                    "Synced {StructureName}: {OrderCount} orders across {ItemCount} item types",
                    structure.Name, market.TotalOrderCount, market.Items.Count);
            }
            catch (Exception ex)
            {
                span?.RecordError(ex);
                AppObservability.SyncErrorsCounter.Add(1);
                _logger.LogError(ex, "Failed to sync market data for {StructureName}", structure.Name);
            }

            structureIndex++;
        }

        progress?.Report((100, "Market sync complete"));
        _logger.LogInformation("Market sync complete for {Count} structure(s)", structures.Count);
        SyncCompleted?.Invoke();
    }

    private async Task<List<MarketOrder>> FetchAllOrdersForStructureAsync(
        KnownStructure structure,
        int totalPages,
        Action<int> onPageCompleted,
        CancellationToken cancellationToken)
    {
        using var span = AppObservability.Tracer.StartActivity("market.fetch_structure_orders", ActivityKind.Internal);
        span?.SetTag("structure.name", structure.Name);
        span?.SetTag("esi.page_count", totalPages);

        if (structure.LocationType == MarketLocationType.NpcStation)
        {
            return await FetchAllRegionOrdersForStationAsync(structure, totalPages, onPageCompleted, cancellationToken);
        }

        return await FetchAllStructureOrdersAsync(structure.StructureId, totalPages, onPageCompleted, cancellationToken);
    }

    private async Task<List<MarketOrder>> FetchAllStructureOrdersAsync(
        StructureId structureId,
        int totalPages,
        Action<int> onPageCompleted,
        CancellationToken cancellationToken)
    {
        var allOrders = new List<MarketOrder>();
        var pagesCompleted = 0;

        // Fetch all pages concurrently (throttled by semaphore)
        var pageTasks = new List<Task<IEnumerable<MarketOrder>>>();
        for (var page = 1; page <= totalPages; page++)
        {
            var p = page;
            pageTasks.Add(FetchWithThrottleAsync(
                async () =>
                {
                    var result = await _esi.Market.ListStructureOrders(structureId, p);
                    Interlocked.Increment(ref pagesCompleted);
                    onPageCompleted(pagesCompleted);
                    return result;
                },
                cancellationToken));
        }

        var results = await Task.WhenAll(pageTasks);
        foreach (var result in results)
        {
            allOrders.AddRange(result);
        }

        return allOrders;
    }

    private async Task<List<MarketOrder>> FetchAllRegionOrdersForStationAsync(
        KnownStructure structure,
        int totalPages,
        Action<int> onPageCompleted,
        CancellationToken cancellationToken)
    {
        var stationId = structure.StructureId.Value;
        var allOrders = new List<MarketOrder>();
        var pagesCompleted = 0;

        // Fetch all pages concurrently (throttled by semaphore)
        var pageTasks = new List<Task<IEnumerable<RegionMarketOrder>>>();
        for (var page = 1; page <= totalPages; page++)
        {
            var p = page;
            pageTasks.Add(FetchWithThrottleAsync(
                async () =>
                {
                    var result = await _esi.Market.ListOrdersInRegion(
                        structure.RegionId, OrderType.All, typeId: null, p);
                    Interlocked.Increment(ref pagesCompleted);
                    onPageCompleted(pagesCompleted);
                    return result;
                },
                cancellationToken));
        }

        var results = await Task.WhenAll(pageTasks);
        foreach (var result in results)
        {
            allOrders.AddRange(result
                .Where(o => o.LocationId.Value == stationId)
                .Cast<MarketOrder>());
        }

        return allOrders;
    }

    private async Task<T> FetchWithThrottleAsync<T>(
        Func<Task<T>> fetchFunc,
        CancellationToken cancellationToken)
    {
        await ConcurrencyLimiter.WaitAsync(cancellationToken);
        try
        {
            return await fetchFunc();
        }
        finally
        {
            ConcurrencyLimiter.Release();
        }
    }

    private static string[] GetPathSegments(
        int marketGroupId,
        Dictionary<int, StaticData.Infrastructure.Entities.InvMarketGroup> marketGroups,
        Dictionary<int, string[]> cache)
    {
        if (cache.TryGetValue(marketGroupId, out var cached))
            return cached;

        var parts = new List<string>();
        var current = marketGroups.GetValueOrDefault(marketGroupId);
        while (current is not null)
        {
            parts.Add(current.MarketGroupName ?? "Unknown");
            current = current.ParentGroupId is not null
                ? marketGroups.GetValueOrDefault(current.ParentGroupId.Value)
                : null;
        }

        parts.Reverse();
        var segments = parts.ToArray();
        cache[marketGroupId] = segments;
        return segments;
    }
}
