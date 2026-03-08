using EveOnline.StaticDataExport.Core;

namespace EveOnline.StaticDataExport.Tests.Unit;

public class DogmaAttributesTests
{
    [Test]
    public async Task ShouldParseDogma()
    {
        var yaml = """
                   attributeID: 3
                   categoryID: 7
                   dataType: 1
                   defaultValue: 0.0
                   description: current structure damage dealt to module
                   displayNameID:
                     de: Gegenstandsschaden
                     en: Item Damage
                   highIsGood: false
                   iconID: 1386
                   name: damage
                   published: true
                   stackable: true
                   tooltipDescriptionID:
                     de: Modulschaden
                     en: Module Damage
                   tooltipTitleID:
                     de: Modulschaden
                     en: Module Damage
                   unitID: 113
                   """;

        var value = EveOnlineYamlSerializer.Deserialize<DogmaAttribute>(yaml);

        await Assert.That(value).IsNotNull();
        await Assert.That(value.Description).IsEqualTo("current structure damage dealt to module");
        await Assert.That(value.DisplayName!.Count).IsEqualTo(2);
        await Assert.That(value.DisplayName!.First().Key).IsEqualTo("de");
        await Assert.That(value.DisplayName!.First().Value).IsEqualTo("Gegenstandsschaden");
        await Assert.That(value.Stackable).IsTrue();
    }
}