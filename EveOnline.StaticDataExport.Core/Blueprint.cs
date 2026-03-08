using YamlDotNet.Serialization;

namespace EveOnline.StaticDataExport.Core;

public class BlueprintCollection : Dictionary<long, Blueprint>
{
}

public class Blueprint
{
    [YamlMember(Alias = "activities")]
    public BlueprintActivities Activities { get; set; }

    [YamlMember(Alias = "blueprintTypeID")]
    public long TypeId { get; set; }

    [YamlMember(Alias = "maxProductionLimit")]
    public int MaxProductionLimit { get; set; }
}

public class BlueprintActivities
{
    [YamlMember(Alias = "copying")]
    public BlueprintCopyingActivity? CopyActivity { get; set; }

    [YamlMember(Alias = "manufacturing")]
    public BlueprintManufacturingActivity? ManufacturingActivity { get; set; }

    [YamlMember(Alias = "invention")]
    public BlueprintInventionActivity? InventionActivity { get; set; }
    
    [YamlMember(Alias = "reaction")]
    public BlueprintReactionActivity? ReactionActivity { get; set; }

    [YamlMember(Alias = "research_material")]
    public BlueprintResearchMaterialActivity? ResearchMaterial { get; set; }
    
    [YamlMember(Alias = "research_time")]
    public BlueprintResearchTimeActivity? ResearchTime { get; set; }
}

public class BlueprintCopyingActivity
{
    [YamlMember(Alias = "products")]
    public IEnumerable<BlueprintProductOutput>? Products { get; set; }
    [YamlMember(Alias = "materials")]
    public IEnumerable<BlueprintMaterialRequirement>? Materials { get; set; }
    [YamlMember(Alias = "skills")]
    public IEnumerable<BlueprintSkillRequirement>? Skills { get; set; }
    [YamlMember(Alias = "time")]
    public long Time { get; set; }
}

public class BlueprintManufacturingActivity
{
    [YamlMember(Alias = "products")]
    public IEnumerable<BlueprintProductOutput>? Products { get; set; }
    [YamlMember(Alias = "materials")]
    public IEnumerable<BlueprintMaterialRequirement>? Materials { get; set; }
    [YamlMember(Alias = "skills")]
    public IEnumerable<BlueprintSkillRequirement>? Skills { get; set; }
    [YamlMember(Alias = "time")]
    public long Time { get; set; }
}

public class BlueprintInventionActivity
{
    [YamlMember(Alias = "products")]
    public IEnumerable<BlueprintProductOutput>? Products { get; set; }
    [YamlMember(Alias = "materials")]
    public IEnumerable<BlueprintMaterialRequirement>? Materials { get; set; }
    [YamlMember(Alias = "skills")]
    public IEnumerable<BlueprintSkillRequirement>? Skills { get; set; }
    [YamlMember(Alias = "time")]
    public long Time { get; set; }
}

public class BlueprintResearchMaterialActivity
{
    [YamlMember(Alias = "products")]
    public IEnumerable<BlueprintProductOutput>? Products { get; set; }
    [YamlMember(Alias = "materials")]
    public IEnumerable<BlueprintMaterialRequirement>? Materials { get; set; }
    [YamlMember(Alias = "skills")]
    public IEnumerable<BlueprintSkillRequirement>? Skills { get; set; }
    [YamlMember(Alias = "time")]
    public long Time { get; set; }
}

public class BlueprintResearchTimeActivity
{
    [YamlMember(Alias = "products")]
    public IEnumerable<BlueprintProductOutput>? Products { get; set; }
    [YamlMember(Alias = "materials")]
    public IEnumerable<BlueprintMaterialRequirement>? Materials { get; set; }
    [YamlMember(Alias = "skills")]
    public IEnumerable<BlueprintSkillRequirement>? Skills { get; set; }
    [YamlMember(Alias = "time")]
    public long Time { get; set; }
}

public class BlueprintReactionActivity
{
    [YamlMember(Alias = "products")]
    public IEnumerable<BlueprintProductOutput>? Products { get; set; }
    [YamlMember(Alias = "materials")]
    public IEnumerable<BlueprintMaterialRequirement>? Materials { get; set; }
    [YamlMember(Alias = "skills")]
    public IEnumerable<BlueprintSkillRequirement>? Skills { get; set; }
    [YamlMember(Alias = "time")]
    public long Time { get; set; }
}

public class BlueprintSkillRequirement
{
    [YamlMember(Alias = "level")]
    public int Level { get; set; }
    [YamlMember(Alias = "typeID")]
    public long TypeId { get; set; }
}

public class BlueprintMaterialRequirement
{
    [YamlMember(Alias = "quantity")]
    public long Quantity { get; set; }
    [YamlMember(Alias = "typeID")]
    public long TypeId { get; set; }
}

public class BlueprintProductOutput
{
    [YamlMember(Alias = "probability")]
    public float? Probability { get; set; }
    [YamlMember(Alias = "quantity")]
    public long Quantity { get; set; }
    [YamlMember(Alias = "typeID")]
    public long TypeId { get; set; }

}