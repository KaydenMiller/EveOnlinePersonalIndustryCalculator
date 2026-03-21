using EveOnline.Core.Ids;
using NodaTime;

namespace EveOnline.Industry.Domain.Events;

/// <summary>
/// Raised when character assets have been synced from ESI.
/// </summary>
public record AssetsSyncedEvent(CharacterId CharacterId, int AssetCount, Instant SyncedAt) : IDomainEvent;
