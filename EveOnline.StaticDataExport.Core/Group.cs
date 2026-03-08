using YamlDotNet.Serialization;

namespace EveOnline.StaticDataExport.Core;

public class GroupCollection : Dictionary<long, Group>
{
}

public class Group
{
    [YamlMember(Alias = "anchorable")]
    public bool Anchorable { get; set; }

    [YamlMember(Alias = "anchored")]
    public bool Anchored { get; set; }

    [YamlMember(Alias = "categoryID")]
    public long CategoryId { get; set; }

    [YamlMember(Alias = "fittableNonSingleton")]
    public bool FittableNonSingleton { get; set; }
    
    [YamlMember(Alias = "iconID")] 
    public long? IconId { get; set; }

    [YamlMember(Alias = "name")]
    public LocalizedStrings Name { get; set; }

    [YamlMember(Alias = "published")]
    public bool Published { get; set; }

    [YamlMember(Alias = "useBasePrice")]
    public bool UseBasePrice { get; set; }
}