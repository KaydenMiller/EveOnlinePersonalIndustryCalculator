using EveOnline.StaticDataExport.Core;

namespace EveOnline.StaticDataExport.Tests.Unit;

public class DogmaEffectsTests
{
    [Test]
    public async Task ShouldParseDogma()
    {
        var yaml = """
                   descriptionID:
                     de: Benötigt einen Low Power Slot
                     en: Requires a low power slot
                   displayNameID:
                     de: Low power
                     en: Low power
                   disallowAutoRepeat: false
                   dischargeAttributeID: 6
                   durationAttributeID: 73
                   effectCategory: 1
                   effectID: 4
                   effectName: shieldBoosting
                   electronicChance: false
                   guid: effects.ShieldBoosting
                   fittingUsageChanceAttributeID: 1093
                   isAssistance: false
                   isOffensive: false
                   isWarpSafe: true
                   propulsionChance: false
                   published: false
                   rangeChance: false
                   trackingSpeedAttributeID: 160
                   modifierInfo:
                   - domain: shipID
                     func: ItemModifier
                     modifiedAttributeID: 263
                     modifyingAttributeID: 72
                     operation: 2
                   sfxName: None
                   """;

        var value = EveOnlineYamlSerializer.Deserialize<DogmaEffect>(yaml);

        await Assert.That(value).IsNotNull();
        await Assert.That(value.Description!.Count).IsEqualTo(2);
        await Assert.That(value.Description!.First().Key).IsEqualTo("de");
        await Assert.That(value.Description!.First().Value).IsEqualTo("Benötigt einen Low Power Slot");
        await Assert.That(value.DisplayName!.Count).IsEqualTo(2);
        await Assert.That(value.DisplayName!.First().Key).IsEqualTo("de");
        await Assert.That(value.DisplayName!.First().Value).IsEqualTo("Low power");
        await Assert.That(value.ModifierInfo!.First().Domain).IsEqualTo("shipID");
        await Assert.That(value.ModifierInfo!.First().Func).IsEqualTo("ItemModifier");
    }
}