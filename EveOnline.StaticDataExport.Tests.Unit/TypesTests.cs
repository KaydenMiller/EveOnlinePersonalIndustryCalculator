using EveOnline.StaticDataExport.Core;
using Type = EveOnline.StaticDataExport.Core.Type;

namespace EveOnline.StaticDataExport.Tests.Unit;

public class TypesTests
{
    [Test]
    public async Task EveTypes()
    {
        var yaml = """
                   0:
                     groupID: 0
                     mass: 1.0
                     name:
                       de: '#System'
                       en: '#System'
                     portionSize: 1
                     published: false
                   2:
                     groupID: 2
                     name:
                       de: Corporation
                       en: Corporation
                     portionSize: 1
                     published: false
                   """;

        var value = EveOnlineYamlSerializer.Deserialize<TypesCollection>(yaml);

        await Assert.That(value).IsEquivalentTo(new TypesCollection
        {
            {
                0,
                new Type
                {
                    GroupId = 0,
                    Mass = 1.0,
                    LocalizedNames = new Dictionary<string, string>
                    {
                        { "de", "#System" },
                        { "en", "#System" }
                    },
                    PortionSize = 1,
                    Published = false
                }
            },
            {
                2,
                new Type
                {
                    GroupId = 2,
                    LocalizedNames = new Dictionary<string, string>
                    {
                        { "de", "Corporation" },
                        { "en", "Corporation" }
                    },
                    PortionSize = 1,
                    Published = false
                }
            }
        });
    }

    [Test]
    public async Task DescriptiveEveTypes()
    {
        var yaml = """
                   6:
                     description:
                       de: Dieser Hauptreihenstern gehört einer Klasse an, die sich oft durch eine gelbe
                         oder gelblich-orange Farbe auszeichnet und über den gewaltigen Wasserstofffusionsprozess
                         im Herzen des Sterns eine enorme Menge Energie erzeugt und ausstrahlt. Im Orbit
                         dieser Planeten können sowohl terrestrische Planeten als auch Gasriesen in unterschiedlicher
                         Anzahl gefunden werden, von denen sich einer oder mehrere in der bewohnbaren
                         Zone befindet.
                       en: "A main-sequence stellar body of a class that is often yellow or yellow-orange
                         in hue, generating and emitting energy from the vast hydrogen fusion process
                         within the heart of the star.\r\n\r\nVarious numbers of planets of the terrestrial
                         and gas giant types are found around these stars and the habitable zones often
                         contain one or more planets."
                     graphicID: 21457
                     groupID: 6
                     mass: 1.0e+18
                     name:
                       de: Sun G5 (Yellow)
                       en: Sun G5 (Yellow)
                     portionSize: 1
                     published: false
                     radius: 10000.0
                     volume: 1.0
                   """;

        var value = EveOnlineYamlSerializer.Deserialize<TypesCollection>(yaml);

        await Assert.That(value).IsEquivalentTo(new TypesCollection
        {
            {
                6,
                new Type
                {
                    GroupId = 6,
                    Mass = 1.0e+18,
                    GraphicId = 21457,
                    LocalizedDescriptions = new LocalizedStrings()
                    {
                        {
                            "de",
                            "Dieser Hauptreihenstern gehört einer Klasse an, die sich oft durch eine gelbe oder gelblich-orange Farbe auszeichnet und über den gewaltigen Wasserstofffusionsprozess im Herzen des Sterns eine enorme Menge Energie erzeugt und ausstrahlt. Im Orbit dieser Planeten können sowohl terrestrische Planeten als auch Gasriesen in unterschiedlicher Anzahl gefunden werden, von denen sich einer oder mehrere in der bewohnbaren Zone befindet."
                        },
                        {
                            "en",
                            "A main-sequence stellar body of a class that is often yellow or yellow-orange in hue, generating and emitting energy from the vast hydrogen fusion process within the heart of the star.\r\n\r\nVarious numbers of planets of the terrestrial and gas giant types are found around these stars and the habitable zones often contain one or more planets."
                        }
                    },
                    LocalizedNames = new Dictionary<string, string>
                    {
                        { "de", "Sun G5 (Yellow)" },
                        { "en", "Sun G5 (Yellow)" }
                    },
                    PortionSize = 1,
                    Published = false,
                    Radius = 10_000.0,
                    Volume = 1.0
                }
            }
        });
    }

    [Test]
    public async Task MasteryEveTypes()
    {
        var yaml = """
                   4302:
                     basePrice: 52500000.0
                     capacity: 500.0
                     description:
                       en: "In YC 113 Empress Jamyl Sarum I challenged <a href=showinfo:30//500003>Amarr</a>
                         ship manufacturers to build a new battlecruiser that would break the stalemate
                         of the Empyrean War. Deviating from the doctrine of brute-force and heavy armor,
                         the engineers at <a href=showinfo:2//1000066>Viziam</a> took inspiration from
                         <a href=showinfo:30//500001>Caldari</a> history.\r\n<br>During the Gallente-Caldari
                         War, the Caldari developed light, maneuverable ships to counter the slow ships
                         of the <a href=showinfo:30//500004>Gallente Federation</a>. This philosophy,
                         along with a cutting-edge powertrain and ultra-light alloy armor plating, led
                         to the Oracle.\r\n<br>The Empire immediately ordered the ship into production.
                         The Empress personally congratulated Viziam Chief Researcher <a href=showinfo:1383//3014474>Parud
                         Vakirokiki</a>, calling the ship \"a work of Divine Grace for the Empire, and
                         retribution to our enemies.\""
                     factionID: 500003
                     graphicID: 11775
                     groupID: 1201
                     marketGroupID: 470
                     mass: 14760000.0
                     masteries:
                       0:
                       - 96
                       - 65
                       - 150
                       - 89
                       - 93
                       - 94
                       1:
                       - 96
                       - 65
                       - 150
                       - 89
                       - 93
                       - 94
                       2:
                       - 96
                       - 65
                       - 150
                       - 89
                       - 93
                       - 94
                       3:
                       - 96
                       - 65
                       - 150
                       - 89
                       - 93
                       - 94
                       4:
                       - 96
                       - 65
                       - 117
                       - 150
                       - 89
                       - 93
                       - 94
                     name:
                       de: Oracle
                       en: Oracle
                     portionSize: 1
                     published: true
                     raceID: 4
                     radius: 199.0
                     sofFactionName: amarrbase
                     soundID: 20061
                     traits:
                       roleBonuses:
                       - bonus: 95
                         bonusText:
                           de: Reduktion des Stromnetz-Bedarfs von <a href=showinfo:3309>großen Energiegeschütztürmen</a>
                           en: reduction in <a href=showinfo:3309>Large Energy Turret</a> powergrid requirement
                         importance: 1
                         unitID: 105
                       - bonus: 50
                         bonusText:
                           de: Reduktion des CPU-Bedarfs von <a href=showinfo:3309>großen Energiegeschütztürmen</a>
                           en: reduction in <a href=showinfo:3309>Large Energy Turret</a> CPU requirement
                         importance: 2
                         unitID: 105
                       - bonus: 50
                         bonusText:
                           de: Reduktion der Aktivierungskosten von <a href=showinfo:3309>großen Energiegeschütztürmen</a>
                           en: reduction in <a href=showinfo:3309>Large Energy Turret</a> activation
                             cost
                         importance: 3
                         unitID: 105
                       types:
                         33095:
                         - bonus: 10
                           bonusText:
                             de: Reduktion der Aktivierungskosten von <a href=showinfo:3309>großen Energiegeschütztürmen</a>
                             en: reduction in <a href=showinfo:3309>Large Energy Turret</a> activation
                               cost
                           importance: 1
                           unitID: 105
                         - bonus: 5
                           bonusText:
                             de: Bonus auf den Schaden von <a href=showinfo:3309>großen Energiegeschütztürmen</a>
                             en: bonus to <a href=showinfo:3309>Large Energy Turret</a> damage
                           importance: 2
                           unitID: 105
                     volume: 234000.0
                   """;

        var value = EveOnlineYamlSerializer.Deserialize<TypesCollection>(yaml);

        await Assert.That(value).IsNotNull();
    }

    [Test]
    public async Task CanParseTraits()
    {
        var yaml = """
                     roleBonuses:
                     - bonus: 95
                       bonusText:
                         de: Reduktion des Stromnetz-Bedarfs von <a href=showinfo:3309>großen Energiegeschütztürmen</a>
                         en: reduction in <a href=showinfo:3309>Large Energy Turret</a> powergrid requirement
                       importance: 1
                       unitID: 105
                     - bonus: 50
                       bonusText:
                         de: Reduktion des CPU-Bedarfs von <a href=showinfo:3309>großen Energiegeschütztürmen</a>
                         en: reduction in <a href=showinfo:3309>Large Energy Turret</a> CPU requirement
                       importance: 2
                       unitID: 105
                     - bonus: 50
                       bonusText:
                         de: Reduktion der Aktivierungskosten von <a href=showinfo:3309>großen Energiegeschütztürmen</a>
                         en: reduction in <a href=showinfo:3309>Large Energy Turret</a> activation
                           cost
                       importance: 3
                       unitID: 105
                     types:
                       33095:
                       - bonus: 10
                         bonusText:
                           de: Reduktion der Aktivierungskosten von <a href=showinfo:3309>großen Energiegeschütztürmen</a>
                           en: reduction in <a href=showinfo:3309>Large Energy Turret</a> activation
                             cost
                         importance: 1
                         unitID: 105
                       - bonus: 5
                         bonusText:
                           de: Bonus auf den Schaden von <a href=showinfo:3309>großen Energiegeschütztürmen</a>
                           en: bonus to <a href=showinfo:3309>Large Energy Turret</a> damage
                         importance: 2
                         unitID: 105
                   """;

        var value = EveOnlineYamlSerializer.Deserialize<Trait>(yaml);

        await Assert.That(value).IsNotNull();
    }
}