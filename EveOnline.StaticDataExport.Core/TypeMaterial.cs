using YamlDotNet.Serialization;

namespace EveOnline.StaticDataExport.Core;

public class TypeMaterialCollection : Dictionary<long, TypeMaterialMap>
{
} 

public class TypeMaterialMap
{
    [YamlMember(Alias = "materials")]
    public IEnumerable<TypeMaterial> Materials { get; set; }
}

public class TypeMaterial
{
    [YamlMember(Alias = "materialTypeID")]
    public long MaterialTypeId { get; set; }
    [YamlMember(Alias = "quantity")]
    public int Quantity { get; set; }
}