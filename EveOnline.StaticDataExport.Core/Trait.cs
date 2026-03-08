using YamlDotNet.Serialization;

namespace EveOnline.StaticDataExport.Core;

public class Trait
{
    [YamlMember(Alias = "iconID")]
    public long? IconId { get; set; }
    [YamlMember(Alias = "miscBonuses")]
    public IEnumerable<TraitMiscBonus>? MiscBonuses { get; set; } = [];
    [YamlMember(Alias = "roleBonuses")]
    public IEnumerable<RoleBonus> RoleBonuses { get; set; }
    [YamlMember(Alias = "types")]
    public TraitTypesCollection TraitTypes { get; set; }
}

public class RoleBonus
{
    [YamlMember(Alias = "bonus")]
    public double Bonus { get; set; }
    [YamlMember(Alias = "bonusText")]
    public Dictionary<string, string> LocalizedBonusText { get; set; }
    [YamlMember(Alias = "importance")]
    public int Importance { get; set; }
    [YamlMember(Alias = "unitID")]
    public long UnitId { get; set; }
}

public class TraitTypesCollection : Dictionary<long, IEnumerable<TraitType>>
{
}

public class TraitMiscBonus
{
    [YamlMember(Alias = "bonusText")]
    public Dictionary<string, string> LocalizedBonusText { get; set; }
    [YamlMember(Alias = "importance")]
    public int Importance { get; set; }
    [YamlMember(Alias = "isPositive")]
    public bool IsPositive { get; set; }
    [YamlMember(Alias = "bonus")]
    public double? Bonus { get; set; }
    [YamlMember(Alias = "unitID")]
    public long UnitId { get; set; }
}

public class TraitType
{
    [YamlMember(Alias = "bonus")]
    public double Bonus { get; set; }
    [YamlMember(Alias = "bonusText")]
    public Dictionary<string, string> LocalizedBonusText { get; set; }
    [YamlMember(Alias = "importance")]
    public int Importance { get; set; }
    [YamlMember(Alias = "unitID")]
    public long UnitId { get; set; }
}