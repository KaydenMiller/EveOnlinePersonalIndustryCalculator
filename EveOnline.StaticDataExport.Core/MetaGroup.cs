using YamlDotNet.Serialization;

namespace EveOnline.StaticDataExport.Core;

public class MetaGroupCollection : Dictionary<long, MetaGroup>
{
}

public class MetaGroup
{
    [YamlMember(Alias = "color")]
    public IEnumerable<float> Color { get; set; }
    
    [YamlMember(Alias = "descriptionID")]
    public LocalizedStrings Description { get; set; }

    [YamlMember(Alias = "nameID")]
    public LocalizedStrings Name { get; set; }

    [YamlMember(Alias = "iconID")]
    public long? IconId { get; set; }

    [YamlMember(Alias = "iconSuffix")]
    public string? IconSuffix { get; set; }
}