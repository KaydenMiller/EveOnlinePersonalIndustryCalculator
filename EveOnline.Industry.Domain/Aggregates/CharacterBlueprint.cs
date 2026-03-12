using System.ComponentModel.DataAnnotations.Schema;
using EveOnline.Core.Ids;

namespace EveOnline.Industry.Domain.Aggregates;

public enum BlueprintType
{
    Original, // BPO (quantity == -2)
    Copy      // BPC (quantity == -1 or positive stacked BPCs)
}

[Table("character_blueprints")]
public class CharacterBlueprint : Entity<long>
{
    [Column("item_id")]
    public long ItemId { get; set; }

    [Column("character_id")]
    public CharacterId CharacterId { get; set; }

    [Column("type_id")]
    public int TypeId { get; set; }

    [Column("type_name")]
    public string TypeName { get; set; } = "";

    [Column("location_id")]
    public long LocationId { get; set; }

    [Column("location_flag")]
    public string LocationFlag { get; set; } = "";

    [Column("material_efficiency")]
    public int MaterialEfficiency { get; set; }

    [Column("time_efficiency")]
    public int TimeEfficiency { get; set; }

    [Column("blueprint_type")]
    public BlueprintType BlueprintType { get; set; }

    [Column("runs")]
    public int Runs { get; set; }

    public CharacterBlueprint()
    {
    }

    public CharacterBlueprint(long itemId) : base(itemId)
    {
        ItemId = itemId;
    }

    public static BlueprintType ParseQuantityToType(int quantity)
    {
        return quantity == -2 ? BlueprintType.Original : BlueprintType.Copy;
    }
}
