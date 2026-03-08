using YamlDotNet.Serialization;

namespace EveOnline.StaticDataExport.Core;

public class DogmaEffectCollection : Dictionary<long, DogmaEffect>
{
}

public class DogmaEffect
{
    [YamlMember(Alias = "descriptionID")]
    public LocalizedStrings? Description { get; set; }
    
    [YamlMember(Alias = "disallowAutoRepeat")]
    public bool DisallowAutoRepeat { get; set; }

    [YamlMember(Alias = "displayNameID")]
    public LocalizedStrings? DisplayName { get; set; }
    
    [YamlMember(Alias = "dischargeAttributeID")]
    public long? DischargeAttributeId { get; set; }

    [YamlMember(Alias = "distribution")]
    public long? Distribution { get; set; }
    
    [YamlMember(Alias = "durationAttributeID")]
    public long? DurationAttributeId { get; set; }
    
    [YamlMember(Alias = "effectCategory")]
    public long EffectCategory { get; set; }
    
    [YamlMember(Alias = "effectID")]
    public long EffectId { get; set; }
    
    [YamlMember(Alias = "effectName")]
    public string EffectName { get; set; }
    
    [YamlMember(Alias = "electronicChance")]
    public bool ElectronicChance { get; set; }

    [YamlMember(Alias = "falloffAttributeID")]
    public long? FalloffAttributeId { get; set; }
    
    [YamlMember(Alias = "fittingUsageChanceAttributeID")]
    public long? FittingUsageChanceAttributeId { get; set; }
    
    /// <summary>
    /// This is just a GUID by the definition of GUID not a GUID.v4 or something. It's just a unique ID made my CCP, and may be an empty string
    /// </summary>
    [YamlMember(Alias = "guid")]
    public string Guid { get; set; }
    
    [YamlMember(Alias = "iconID")]
    public long? IconId { get; set; }
    
    [YamlMember(Alias = "isAssistance")]
    public bool IsAssistance { get; set; }
    
    [YamlMember(Alias = "isOffensive")]
    public bool IsOffensive { get; set; }
    
    [YamlMember(Alias = "isWarpSafe")]
    public bool IsWarpSafe { get; set; }
    
    [YamlMember(Alias = "modifierInfo")]
    public IEnumerable<DogmaEffectModifierInfo>? ModifierInfo { get; set; }

    [YamlMember(Alias = "npcActivationChanceAttributeID")]
    public long? NpcActivationChanceAttributeId { get; set; }

    [YamlMember(Alias = "npcUsageChanceAttributeID")]
    public long? NpcUsageChanceAttributeId { get; set; }
    
    [YamlMember(Alias = "propulsionChance")]
    public bool PropulsionChance { get; set; }
    
    [YamlMember(Alias = "published")]
    public bool Published { get; set; }

    [YamlMember(Alias = "rangeAttributeID")]
    public long? RangeAttributeId { get; set; }
    
    [YamlMember(Alias = "rangeChance")]
    public bool RangeChance { get; set; }

    [YamlMember(Alias = "resistanceAttributeID")]
    public long? ResistanceAttributeId { get; set; }

    [YamlMember(Alias = "trackingSpeedAttributeID")]
    public long? TrackingSpeedAttributeId { get; set; }

    [YamlMember(Alias = "sfxName")]
    public string? SfxName { get; set; }
}

public class DogmaEffectModifierInfo
{
    [YamlMember(Alias = "domain")]
    public string Domain { get; set; }
    
    [YamlMember(Alias = "effectID")]
    public long? EffectId { get; set; }

    [YamlMember(Alias = "func")]
    public string Func { get; set; }

    [YamlMember(Alias = "groupID")]
    public long? GroupId { get; set; }

    [YamlMember(Alias = "modifiedAttributeID")]
    public long ModifiedAttributeId { get; set; }

    [YamlMember(Alias = "modifyingAttributeID")]
    public long ModifyingAttributeId { get; set; }

    [YamlMember(Alias = "operation")]
    public long Operation { get; set; }

    [YamlMember(Alias = "skillTypeID")]
    public long? SkillTypeId { get; set; }
}