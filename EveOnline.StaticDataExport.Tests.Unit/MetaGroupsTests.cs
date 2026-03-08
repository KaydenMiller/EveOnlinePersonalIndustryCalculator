using EveOnline.StaticDataExport.Core;

namespace EveOnline.StaticDataExport.Tests.Unit;

public class MetaGroupsTests
{
    [Test]
    public async Task ShouldParseMetaGroup()
    {
        var yaml = """
                   color:
                   - 0.1803921568627451
                   - 0.7058823529411765
                   - 0.8745098039215686
                   - 1.0
                   descriptionID:
                     de: Dieser Gegenstand ist nur für eine begrenzte Zeit verfügbar.
                     en: This item is only available for a limited time.
                   iconID: 24154
                   iconSuffix: limited
                   nameID:
                     de: Begrenzte Zeit
                     en: Limited Time
                   """;

        var value = EveOnlineYamlSerializer.Deserialize<MetaGroup>(yaml);

        await Assert.That(value).IsNotNull();
        await Assert.That(value.Color.Count()).IsEqualTo(4);
        await Assert.That(value.Description.First().Key).IsEqualTo("de");
        await Assert.That(value.Description.First().Value).IsEqualTo("Dieser Gegenstand ist nur für eine begrenzte Zeit verfügbar.");
    }
}