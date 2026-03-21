using System.ComponentModel.DataAnnotations.Schema;
using EveOnline.Core.Ids;
using EveOnline.Industry.Domain;
using NodaTime;

namespace EveOnline.Industry.Domain.Aggregates.Asset;

[Table("character_assets")]
public class CharacterAsset : Entity<long>
{
    [Column("item_id")]
    public long ItemId { get; set; }

    [Column("character_id")]
    public CharacterId CharacterId { get; set; }

    [Column("type_id")]
    public int TypeId { get; set; }

    [Column("location_id")]
    public long LocationId { get; set; }

    [Column("location_flag")]
    public string LocationFlag { get; set; } = "";

    [Column("location_type")]
    public string LocationType { get; set; } = "";

    [Column("quantity")]
    public int Quantity { get; set; }

    [Column("is_singleton")]
    public bool IsSingleton { get; set; }

    [Column("type_name")]
    public string TypeName { get; set; } = "";

    [Column("location_name")]
    public string? LocationName { get; set; }

    [Column("volume")]
    public double? Volume { get; set; }

    [Column("synced_at")]
    public Instant SyncedAt { get; set; }

    public CharacterAsset() : base(0) { }
    public CharacterAsset(long itemId) : base(itemId) { ItemId = itemId; }
}
