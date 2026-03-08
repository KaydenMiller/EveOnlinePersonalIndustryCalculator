using YamlDotNet.Serialization;

namespace EveOnline.StaticDataExport.Core;

public class MarketGroupCollection : Dictionary<long, MarketGroup>
{
}

public class MarketGroup
{
    [YamlMember(Alias = "descriptionID")]
    public LocalizedStrings Description { get; set; }

    [YamlMember(Alias = "hasTypes")]
    public bool HasTypes { get; set; }

    [YamlMember(Alias = "iconID")]
    public long IconId { get; set; }

    [YamlMember(Alias = "nameID")]
    public LocalizedStrings Name { get; set; }

    [YamlMember(Alias = "parentGroupID")]
    public long? ParentGroupId { get; set; }
}