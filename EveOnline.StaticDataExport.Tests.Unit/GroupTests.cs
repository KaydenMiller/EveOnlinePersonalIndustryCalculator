using EveOnline.StaticDataExport.Core;

namespace EveOnline.StaticDataExport.Tests.Unit;

public class GroupTests
{
    [Test]
    public async Task ShouldParseDogma()
    {
        var yaml = """
                   anchorable: false
                   anchored: false
                   categoryID: 0
                   fittableNonSingleton: false
                   iconID: 1
                   name:
                     de: '#System'
                     en: '#System'
                   published: false
                   useBasePrice: false
                   """;

        var value = EveOnlineYamlSerializer.Deserialize<Group>(yaml);

        await Assert.That(value).IsNotNull();
        await Assert.That(value.Anchorable).IsFalse();
        await Assert.That(value.Anchored).IsFalse();
        await Assert.That(value.CategoryId).IsEqualTo(0);
        await Assert.That(value.FittableNonSingleton).IsFalse();
        await Assert.That(value.IconId).IsEqualTo(1);
        await Assert.That(value.Name).IsNotNull();
        await Assert.That(value.Name.Count).IsEqualTo(2);
        await Assert.That(value.Name.First().Key).IsEqualTo("de");
        await Assert.That(value.Name.First().Value).IsEqualTo("#System");
        await Assert.That(value.Published).IsFalse();
        await Assert.That(value.UseBasePrice).IsFalse();
    }
}