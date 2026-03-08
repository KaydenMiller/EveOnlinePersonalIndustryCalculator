using YamlDotNet.Serialization;

namespace EveOnline.StaticDataExport.Core;

public class TypeDogmaCollection : Dictionary<long, TypeDogma>
{
}

public class TypeDogma
{
    [YamlMember(Alias = "dogmaAttributes")]
    public IEnumerable<TypeDogmaAttribute> DogmaAttributes { get; set; }
    
    [YamlMember(Alias = "dogmaEffects")]
    public IEnumerable<TypeDogmaEffect> DogmaEffects { get; set; }   
}

public class TypeDogmaAttribute
{
    [YamlMember(Alias = "attributeID")]
    public long AttributeId { get; set; }
    
    [YamlMember(Alias = "value")]
    public float Value { get; set; }
}

public class TypeDogmaEffect
{
    [YamlMember(Alias = "effectID")]
    public long EffectId { get; set; }

    [YamlMember(Alias = "isDefault")]
    public bool IsDefault { get; set; }
}