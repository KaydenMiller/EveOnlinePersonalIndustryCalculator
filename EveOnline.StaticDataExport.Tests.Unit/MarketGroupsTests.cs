using EveOnline.StaticDataExport.Core;

namespace EveOnline.StaticDataExport.Tests.Unit;

public class MarketGroupsTests
{
    [Test]
    public async Task ShouldParseMarketGroup()
    {
        var yaml = """
                   descriptionID:
                     de: Ausrüstungsmodule für Raumschiffe. Dazu gehören viele Arten von Waffen, Elektronik-,
                       Technik-, Panzerungs-, Schild- und Antriebssystemen.
                     en: Equipment modules for spaceships, including many types of weapon, electronic,
                       engineering, armor, shield and propulsion systems
                   hasTypes: false
                   iconID: 1432
                   nameID:
                     de: Schiffsausrüstung
                     en: Ship Equipment
                   """;

        var value = EveOnlineYamlSerializer.Deserialize<MarketGroup>(yaml);

        await Assert.That(value).IsNotNull();
        await Assert.That(value.Description.Count).IsEqualTo(2);
        await Assert.That(value.HasTypes).IsFalse();
        await Assert.That(value.IconId).IsEqualTo(1432);
        await Assert.That(value.Name.Count).IsEqualTo(2);
    }
}