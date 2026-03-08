using YamlDotNet.Serialization;

namespace EveOnline.StaticDataExport.Core;

public class TypesCollection : Dictionary<long, Type>
{
}

public class Type
{
    [YamlMember(Alias = "groupID")]
    public long GroupId { get; set; }

    [YamlMember(Alias = "capacity")]
    public double? Capacity { get; set; }

    [YamlMember(Alias = "metaGroupID")]
    public float? MetaGroupId { get; set; }

    [YamlMember(Alias = "marketGroupID")]
    public long MarketGroupId { get; set; }
    
    [YamlMember(Alias = "mass")]
    public double? Mass { get; set; }

    [YamlMember(Alias = "description")]
    public LocalizedStrings? LocalizedDescriptions { get; set; }

    [YamlMember(Alias = "sofFactionName")]
    public string? SofFactionName { get; set; }

    [YamlMember(Alias = "variationParentTypeID")]
    public long? VariationParentTypeID { get; set; }

    [YamlMember(Alias = "graphicID")]
    public long? GraphicId { get; set; }

    [YamlMember(Alias = "soundID")]
    public long? SoundId { get; set; }
    
    [YamlMember(Alias = "raceID")]
    public long? RaceId { get; set; }
    
    [YamlMember(Alias = "factionID")]
    public long? FactionId { get; set; }
    
    [YamlMember(Alias = "iconID")]
    public long? IconId { get; set; }

    [YamlMember(Alias = "sofMaterialSetID")]
    public long? SofMaterialSetId { get; set; }
    
    [YamlMember(Alias = "name")]
    public Dictionary<string, string> LocalizedNames { get; set; }
    
    [YamlMember(Alias = "portionSize")]
    public long PortionSize { get; set; }
    
    [YamlMember(Alias = "published")]
    public bool Published { get; set; }

    [YamlMember(Alias = "radius")]
    public double? Radius { get; set; }
    
    [YamlMember(Alias = "volume")]
    public double? Volume { get; set; }
    
    [YamlMember(Alias = "basePrice")]
    public double? BasePrice { get; set; }
    
    [YamlMember(Alias = "masteries")]
    public Masteries? Masteries { get; set; }
    
    [YamlMember(Alias = "traits")]
    public Trait? Traits { get; set; }
}