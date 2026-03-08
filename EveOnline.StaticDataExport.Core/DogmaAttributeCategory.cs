using YamlDotNet.Serialization;

namespace EveOnline.StaticDataExport.Core;

public class DogmaAttributeCategoryCollection : Dictionary<long, DogmaAttributeCategory>
{
}

public class DogmaAttributeCategory
{
    [YamlMember(Alias = "description")]
    public string? Description { get; set; }

    [YamlMember(Alias = "name")]
    public string Name { get; set; }
}