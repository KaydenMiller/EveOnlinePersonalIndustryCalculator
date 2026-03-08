using EveOnline.StaticDataExport.Core;

var typeMaterialYaml = File.ReadAllText("./Assets/sde/fsd/typeMaterials.yaml");
var typeMaterial = EveOnlineYamlSerializer.Deserialize<TypeMaterialCollection>(typeMaterialYaml);
Console.WriteLine(typeMaterial.Count);

var dogmaAttributesYaml = File.ReadAllText("./Assets/sde/fsd/dogmaAttributes.yaml");
var dogmaAttributes = EveOnlineYamlSerializer.Deserialize<DogmaAttributeCollection>(dogmaAttributesYaml);
Console.WriteLine(dogmaAttributes.Count);

var dogmaAttributeCategoriesYaml = File.ReadAllText("./Assets/sde/fsd/dogmaAttributeCategories.yaml");
var dogmaAttributeCategories = EveOnlineYamlSerializer.Deserialize<DogmaAttributeCategoryCollection>(dogmaAttributeCategoriesYaml);
Console.WriteLine(dogmaAttributeCategories.Count);

var blueprintsYaml = File.ReadAllText("./Assets/sde/fsd/blueprints.yaml");
var blueprints = EveOnlineYamlSerializer.Deserialize<BlueprintCollection>(blueprintsYaml);
Console.WriteLine(blueprints.Count);

var metaGroupsYaml = File.ReadAllText("./Assets/sde/fsd/metaGroups.yaml");
var metaGroups = EveOnlineYamlSerializer.Deserialize<MetaGroupCollection>(metaGroupsYaml);
Console.WriteLine(metaGroups.Count);

var marketGroupsYaml = File.ReadAllText("./Assets/sde/fsd/marketGroups.yaml");
var marketGroups = EveOnlineYamlSerializer.Deserialize<MarketGroupCollection>(marketGroupsYaml);
Console.WriteLine(marketGroups.Count);

var groupsYaml = File.ReadAllText("./Assets/sde/fsd/groups.yaml");
var groups = EveOnlineYamlSerializer.Deserialize<GroupCollection>(groupsYaml);
Console.WriteLine(groups.Count);

var dogmaEffectsYaml = File.ReadAllText("./Assets/sde/fsd/dogmaEffects.yaml");
var dogmaEffects = EveOnlineYamlSerializer.Deserialize<DogmaEffectCollection>(dogmaEffectsYaml);
Console.WriteLine(dogmaEffects.Count);

var typesYaml = File.ReadAllText("./Assets/sde/fsd/types.yaml");
var types = EveOnlineYamlSerializer.Deserialize<TypesCollection>(typesYaml);
Console.WriteLine(types.Count);

