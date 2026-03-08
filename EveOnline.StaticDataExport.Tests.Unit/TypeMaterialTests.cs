using EveOnline.StaticDataExport.Core;

namespace EveOnline.StaticDataExport.Tests.Unit;

public class TypeMaterialTests
{
    [Test]
    public async Task ShouldParseTypeMaterialsYaml()
    {
      var yaml = """
                 materials:
                 - materialTypeID: 34
                   quantity: 538
                 - materialTypeID: 35
                   quantity: 69
                 - materialTypeID: 37
                   quantity: 4
                 - materialTypeID: 38
                   quantity: 2
                 - materialTypeID: 28361
                   quantity: 1
                 - materialTypeID: 28362
                   quantity: 1
                 - materialTypeID: 28363
                   quantity: 1
                 """;

      var value = EveOnlineYamlSerializer.Deserialize<TypeMaterialMap>(yaml);

      await Assert.That(value).IsNotNull();
      await Assert.That(value.Materials.Count()).IsEqualTo(7);
      await Assert.That(value.Materials.First().MaterialTypeId).IsEqualTo(34);
      await Assert.That(value.Materials.First().Quantity).IsEqualTo(538);
    }
}