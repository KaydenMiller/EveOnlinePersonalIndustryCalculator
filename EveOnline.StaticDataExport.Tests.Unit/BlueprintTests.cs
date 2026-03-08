using EveOnline.StaticDataExport.Core;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace EveOnline.StaticDataExport.Tests.Unit;

public class BlueprintTests
{
  
    [Test]
    public async Task ShouldParseBlueprint()
    {
      // Arrange
      var yaml = """
                   activities:
                     copying:
                       time: 600
                     invention:
                       time: 1200
                     manufacturing:
                       time: 1800
                       materials:
                         - typeID: 34
                           quantity: 100
                       products:
                         - typeID: 35
                           quantity: 1
                     research_material:
                       time: 2400
                     research_time:
                       time: 3600
                   blueprintTypeID: 12345
                   maxProductionLimit: 100
                 """;
      
      // Act
      var blueprint = EveOnlineYamlSerializer.Deserialize<Blueprint>(yaml);

      // Assert
      await Assert.That(blueprint.TypeId).IsEqualTo(12345);
      await Assert.That(blueprint.MaxProductionLimit).IsEqualTo(100);
      await Assert.That(blueprint.Activities.CopyActivity!.Time).IsEqualTo(600);
      await Assert.That(blueprint.Activities.ManufacturingActivity!.Time).IsEqualTo(1800);
      await Assert.That(blueprint.Activities.ManufacturingActivity!.Materials.First().TypeId).IsEqualTo(34);
      await Assert.That(blueprint.Activities.ManufacturingActivity!.Materials.First().Quantity).IsEqualTo(100);
      await Assert.That(blueprint.Activities.ManufacturingActivity!.Products.First().TypeId).IsEqualTo(35);
      await Assert.That(blueprint.Activities.ManufacturingActivity!.Products.First().Quantity).IsEqualTo(1);
      await Assert.That(blueprint.Activities.InventionActivity!.Time).IsEqualTo(1200);
      await Assert.That(blueprint.Activities.InventionActivity!.Materials).IsNull();
      await Assert.That(blueprint.Activities.InventionActivity!.Products).IsNull();
      await Assert.That(blueprint.Activities.InventionActivity!.Skills).IsNull();
      await Assert.That(blueprint.Activities.ResearchMaterial!.Time).IsEqualTo(2400);
      await Assert.That(blueprint.Activities.ResearchTime!.Time).IsEqualTo(3600);
    }
  
    [Test]
    public async Task ShouldParseDictionary()
    {
        var yaml = """
                   682:
                     activities:
                       copying:
                         time: 480
                       manufacturing:
                         materials:
                         - quantity: 133
                           typeID: 38
                         products:
                         - quantity: 1
                           typeID: 166
                         time: 600
                       research_material:
                         time: 210
                       research_time:
                         time: 210
                     blueprintTypeID: 682
                     maxProductionLimit: 300
                   683:
                     activities:
                       copying:
                         time: 4800
                       invention:
                         materials:
                         - quantity: 2
                           typeID: 20416
                         - quantity: 2
                           typeID: 25887
                         products:
                         - probability: 0.3
                           quantity: 1
                           typeID: 39581
                         skills:
                         - level: 1
                           typeID: 11442
                         - level: 1
                           typeID: 11454
                         - level: 1
                           typeID: 21790
                         time: 63900
                   """;

        var value = EveOnlineYamlSerializer.Deserialize<BlueprintCollection>(yaml);

        await Assert.That(value.Count).IsEqualTo(2);
        await Assert.That(value.First().Key).IsEqualTo(682);
        await Assert.That(value.First().Value.MaxProductionLimit).IsEqualTo(300);
    }
}