using EveOnline.StaticDataExport.Core;

namespace EveOnline.StaticDataExport.Tests.Unit;

public class TypeDogmaTests
{
    [Test]
    public async Task ShouldParseDogma()
    {
        var yaml = """
                   dogmaAttributes:
                   - attributeID: 6
                     value: 0.0
                   - attributeID: 9
                     value: 40.0
                   - attributeID: 30
                     value: 6.0
                   dogmaEffects:
                   - effectID: 12
                     isDefault: false
                   - effectID: 16
                     isDefault: false
                   - effectID: 34
                     isDefault: true
                   """;

        var value = EveOnlineYamlSerializer.Deserialize<TypeDogma>(yaml);

        await Assert.That(value).IsNotNull();
        await Assert.That(value.DogmaAttributes.Count()).IsEqualTo(3);
        await Assert.That(value.DogmaAttributes.First().AttributeId).IsEqualTo(6);
        await Assert.That(value.DogmaAttributes.First().Value).IsEqualTo(0.0f);
        await Assert.That(value.DogmaEffects.Count()).IsEqualTo(3);
        await Assert.That(value.DogmaEffects.First().EffectId).IsEqualTo(12);
        await Assert.That(value.DogmaEffects.First().IsDefault).IsFalse();
        await Assert.That(value.DogmaEffects.Last().IsDefault).IsTrue();
    }
    
    [Test]
    public async Task ShouldParseDogmaCollection()
    {
      var yaml = """
                 8815:
                   dogmaAttributes:
                   - attributeID: 6
                     value: 0.0
                   - attributeID: 9
                     value: 40.0
                   - attributeID: 30
                     value: 2.0
                   dogmaEffects:
                   - effectID: 12
                     isDefault: false
                   - effectID: 16
                     isDefault: false
                   - effectID: 34
                     isDefault: true
                 8817:
                   dogmaAttributes:
                   - attributeID: 6
                     value: 0.0
                   - attributeID: 9
                     value: 40.0
                   - attributeID: 30
                     value: 2.0
                   dogmaEffects:
                   - effectID: 12
                     isDefault: false
                   - effectID: 16
                     isDefault: false
                   - effectID: 34
                     isDefault: true
                 """;

      var value = EveOnlineYamlSerializer.Deserialize<TypeDogmaCollection>(yaml);

      await Assert.That(value).IsNotNull();
      await Assert.That(value.Count).IsEqualTo(2);
    }
}