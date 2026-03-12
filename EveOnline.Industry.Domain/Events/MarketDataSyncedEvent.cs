using EveOnline.Core.Ids;
using NodaTime;

namespace EveOnline.Industry.Domain.Events;

/// <summary>
/// Raised when market data for a structure has been synced from ESI.
/// </summary>
public record MarketDataSyncedEvent(StructureId StructureId, int OrderCount, Instant SyncedAt) : IDomainEvent;
