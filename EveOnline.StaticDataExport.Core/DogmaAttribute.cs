using YamlDotNet.Serialization;

namespace EveOnline.StaticDataExport.Core;

public class DogmaAttributeCollection : Dictionary<long, DogmaAttribute>
{
}

public class DogmaAttribute
{
    [YamlMember(Alias = "attributeID")]
    public long AttributeId { get; set; }

    [YamlMember(Alias = "categoryID")]
    public long CategoryId { get; set; }

    [YamlMember(Alias = "chargeRechargeTimeID")]
    public long? ChargeRechargeTimeId { get; set; }

    [YamlMember(Alias = "dataType")]
    public long DataType { get; set; }

    [YamlMember(Alias = "defaultValue")]
    public float DefaultValue { get; set; }

    [YamlMember(Alias = "description")]
    public string Description { get; set; }

    [YamlMember(Alias = "displayNameID")]
    public LocalizedStrings? DisplayName { get; set; }

    [YamlMember(Alias = "displayWhenZero")]
    public bool? DisplayWhenZero { get; set; }

    [YamlMember(Alias = "highIsGood")]
    public bool HighIsGood { get; set; }

    [YamlMember(Alias = "iconID")]
    public long? IconId { get; set; }

    [YamlMember(Alias = "maxAttributeID")]
    public long? MaxAttributeId { get; set; }
    
    [YamlMember(Alias = "minAttributeID")]
    public long? MinAttributeId { get; set; }

    [YamlMember(Alias = "name")]
    public string Name { get; set; }

    [YamlMember(Alias = "published")]
    public bool Published { get; set; }

    [YamlMember(Alias = "stackable")]
    public bool Stackable { get; set; }

    [YamlMember(Alias = "tooltipDescriptionID")]
    public LocalizedStrings? TooltipDescription { get; set; }

    [YamlMember(Alias = "tooltipTitleID")]
    public LocalizedStrings? TooltipTitle { get; set; }

    [YamlMember(Alias = "unitID")]
    public long? UnitId { get; set; }
}