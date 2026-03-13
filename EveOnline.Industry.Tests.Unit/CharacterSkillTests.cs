using EveOnline.Industry.ViewModels;

namespace EveOnline.Industry.Tests.Unit;

public class CharacterSkillTests
{
    // --- LevelDisplay ---

    [Test]
    public async Task LevelDisplay_Level0_AllEmpty()
    {
        var row = CreateSkillRow(activeLevel: 0);
        await Assert.That(row.LevelDisplay).IsEqualTo("\u25CB\u25CB\u25CB\u25CB\u25CB");
    }

    [Test]
    public async Task LevelDisplay_Level1_OneFilled()
    {
        var row = CreateSkillRow(activeLevel: 1);
        await Assert.That(row.LevelDisplay).IsEqualTo("\u25CF\u25CB\u25CB\u25CB\u25CB");
    }

    [Test]
    public async Task LevelDisplay_Level3_ThreeFilled()
    {
        var row = CreateSkillRow(activeLevel: 3);
        await Assert.That(row.LevelDisplay).IsEqualTo("\u25CF\u25CF\u25CF\u25CB\u25CB");
    }

    [Test]
    public async Task LevelDisplay_Level5_AllFilled()
    {
        var row = CreateSkillRow(activeLevel: 5);
        await Assert.That(row.LevelDisplay).IsEqualTo("\u25CF\u25CF\u25CF\u25CF\u25CF");
    }

    [Test]
    public async Task LevelDisplay_HasCorrectLength()
    {
        for (int level = 0; level <= 5; level++)
        {
            var row = CreateSkillRow(activeLevel: level);
            await Assert.That(row.LevelDisplay.Length).IsEqualTo(5);
        }
    }

    // --- SkillpointsFormatted ---

    [Test]
    public async Task SkillpointsFormatted_FormatsWithThousandsSeparator()
    {
        var row = CreateSkillRow(skillpoints: 1_280_000);
        await Assert.That(row.SkillpointsFormatted).IsEqualTo("1,280,000");
    }

    [Test]
    public async Task SkillpointsFormatted_SmallValue()
    {
        var row = CreateSkillRow(skillpoints: 250);
        await Assert.That(row.SkillpointsFormatted).IsEqualTo("250");
    }

    [Test]
    public async Task SkillpointsFormatted_Zero()
    {
        var row = CreateSkillRow(skillpoints: 0);
        await Assert.That(row.SkillpointsFormatted).IsEqualTo("0");
    }

    // --- SkillGroupNode ---

    [Test]
    public async Task GroupSpFormatted_FormatsWithSeparatorAndSuffix()
    {
        var group = new SkillGroupNode
        {
            GroupName = "Spaceship Command",
            GroupSp = 12_450_000,
            SkillCount = 42,
            Skills = []
        };

        await Assert.That(group.GroupSpFormatted).IsEqualTo("12,450,000 SP");
    }

    // --- Skill grouping logic ---

    [Test]
    public async Task GroupingLogic_SkillsGroupedByGroupName()
    {
        var skills = new List<CharacterSkillRow>
        {
            CreateSkillRow(skillName: "Caldari Frigate", groupName: "Spaceship Command"),
            CreateSkillRow(skillName: "Small Hybrid Turret", groupName: "Gunnery"),
            CreateSkillRow(skillName: "Caldari Cruiser", groupName: "Spaceship Command"),
            CreateSkillRow(skillName: "Medium Hybrid Turret", groupName: "Gunnery"),
            CreateSkillRow(skillName: "Hull Upgrades", groupName: "Mechanics"),
        };

        var groups = skills
            .GroupBy(s => s.GroupName)
            .OrderBy(g => g.Key)
            .Select(g => new SkillGroupNode
            {
                GroupName = g.Key,
                SkillCount = g.Count(),
                GroupSp = g.Sum(s => s.Skillpoints),
                Skills = g.OrderBy(s => s.SkillName).ToList()
            })
            .ToList();

        await Assert.That(groups.Count).IsEqualTo(3);
        await Assert.That(groups[0].GroupName).IsEqualTo("Gunnery");
        await Assert.That(groups[0].SkillCount).IsEqualTo(2);
        await Assert.That(groups[1].GroupName).IsEqualTo("Mechanics");
        await Assert.That(groups[2].GroupName).IsEqualTo("Spaceship Command");
        await Assert.That(groups[2].SkillCount).IsEqualTo(2);
    }

    [Test]
    public async Task GroupingLogic_SkillsSortedAlphabeticallyWithinGroup()
    {
        var skills = new List<CharacterSkillRow>
        {
            CreateSkillRow(skillName: "Caldari Cruiser", groupName: "Spaceship Command"),
            CreateSkillRow(skillName: "Amarr Frigate", groupName: "Spaceship Command"),
            CreateSkillRow(skillName: "Caldari Frigate", groupName: "Spaceship Command"),
        };

        var sorted = skills.OrderBy(s => s.SkillName).ToList();

        await Assert.That(sorted[0].SkillName).IsEqualTo("Amarr Frigate");
        await Assert.That(sorted[1].SkillName).IsEqualTo("Caldari Cruiser");
        await Assert.That(sorted[2].SkillName).IsEqualTo("Caldari Frigate");
    }

    // --- Search filtering ---

    [Test]
    public async Task SearchFilter_ExactSubstring_MatchesSkillName()
    {
        var skills = new List<CharacterSkillRow>
        {
            CreateSkillRow(skillName: "Caldari Frigate"),
            CreateSkillRow(skillName: "Small Hybrid Turret"),
            CreateSkillRow(skillName: "Caldari Cruiser"),
        };

        var pattern = "Caldari";
        var filtered = skills
            .Where(s => Helpers.SearchHelpers.FuzzyMatch(s.SkillName, pattern))
            .ToList();

        await Assert.That(filtered.Count).IsEqualTo(2);
    }

    [Test]
    public async Task SearchFilter_TypoTolerance_MatchesCloseSpelling()
    {
        var skills = new List<CharacterSkillRow>
        {
            CreateSkillRow(skillName: "Caldari Frigate"),
            CreateSkillRow(skillName: "Small Hybrid Turret"),
        };

        var pattern = "Caldri"; // typo
        var filtered = skills
            .Where(s => Helpers.SearchHelpers.FuzzyMatch(s.SkillName, pattern))
            .ToList();

        await Assert.That(filtered.Count).IsEqualTo(1);
        await Assert.That(filtered[0].SkillName).IsEqualTo("Caldari Frigate");
    }

    [Test]
    public async Task SearchFilter_NoMatch_ReturnsEmpty()
    {
        var skills = new List<CharacterSkillRow>
        {
            CreateSkillRow(skillName: "Caldari Frigate"),
            CreateSkillRow(skillName: "Small Hybrid Turret"),
        };

        var pattern = "Minmatar";
        var filtered = skills
            .Where(s => Helpers.SearchHelpers.FuzzyMatch(s.SkillName, pattern))
            .ToList();

        await Assert.That(filtered.Count).IsEqualTo(0);
    }

    [Test]
    public async Task LevelText_ShowsCorrectFormat()
    {
        var row = CreateSkillRow(activeLevel: 4);
        await Assert.That(row.LevelText).IsEqualTo("Level 4");
    }

    // --- Magic 14 ---

    [Test]
    public async Task IsMagic14_KnownSkill_ReturnsTrue()
    {
        var row = CreateSkillRow(skillName: "CPU Management");
        await Assert.That(row.IsMagic14).IsTrue();
    }

    [Test]
    public async Task IsMagic14_UnknownSkill_ReturnsFalse()
    {
        var row = CreateSkillRow(skillName: "Caldari Frigate");
        await Assert.That(row.IsMagic14).IsFalse();
    }

    [Test]
    public async Task IsMagic14_CaseInsensitive()
    {
        var row = CreateSkillRow(skillName: "cpu management");
        await Assert.That(row.IsMagic14).IsTrue();
    }

    [Test]
    public async Task Magic14Skills_Contains14Skills()
    {
        await Assert.That(CharacterProfileViewModel.Magic14Skills.Count).IsEqualTo(14);
    }

    [Test]
    public async Task Magic14Skills_ContainsAllExpectedSkills()
    {
        var expected = new[]
        {
            "CPU Management", "Power Grid Management",
            "Capacitor Management", "Capacitor Systems Operation",
            "Shield Management", "Shield Operation",
            "Hull Upgrades", "Mechanics",
            "Navigation", "Evasive Maneuvering",
            "Warp Drive Operation", "Spaceship Command",
            "Long Range Targeting", "Signature Analysis"
        };

        foreach (var skill in expected)
            await Assert.That(CharacterProfileViewModel.Magic14Skills.Contains(skill)).IsTrue();
    }

    [Test]
    public async Task Magic14Filter_OnlyShowsMagic14Skills()
    {
        var skills = new List<CharacterSkillRow>
        {
            CreateSkillRow(skillName: "CPU Management"),
            CreateSkillRow(skillName: "Caldari Frigate"),
            CreateSkillRow(skillName: "Hull Upgrades"),
            CreateSkillRow(skillName: "Small Hybrid Turret"),
        };

        var filtered = skills
            .Where(s => CharacterProfileViewModel.Magic14Skills.Contains(s.SkillName))
            .ToList();

        await Assert.That(filtered.Count).IsEqualTo(2);
        await Assert.That(filtered[0].SkillName).IsEqualTo("CPU Management");
        await Assert.That(filtered[1].SkillName).IsEqualTo("Hull Upgrades");
    }

    [Test]
    public async Task SkillGroupNode_HasMagic14Skills_TrueWhenContainsMagic14()
    {
        var group = new SkillGroupNode
        {
            GroupName = "Engineering",
            SkillCount = 2,
            GroupSp = 200000,
            Skills =
            [
                CreateSkillRow(skillName: "CPU Management"),
                CreateSkillRow(skillName: "Electronics Upgrades"),
            ]
        };

        await Assert.That(group.HasMagic14Skills).IsTrue();
    }

    [Test]
    public async Task SkillGroupNode_HasMagic14Skills_FalseWhenNone()
    {
        var group = new SkillGroupNode
        {
            GroupName = "Spaceship Command",
            SkillCount = 2,
            GroupSp = 200000,
            Skills =
            [
                CreateSkillRow(skillName: "Caldari Frigate"),
                CreateSkillRow(skillName: "Caldari Cruiser"),
            ]
        };

        await Assert.That(group.HasMagic14Skills).IsFalse();
    }

    // --- Column distribution ---

    [Test]
    public async Task ColumnDistribution_GroupsDistributedAcross3Columns()
    {
        // 6 groups of equal size should distribute 2 per column
        var groups = Enumerable.Range(0, 6)
            .Select(i => new SkillGroupNode
            {
                GroupName = $"Group {i}",
                SkillCount = 5,
                GroupSp = 50000,
                Skills = []
            }).ToList();

        var (col1, col2, col3) = DistributeTestGroups(groups);

        await Assert.That(col1.Count).IsEqualTo(2);
        await Assert.That(col2.Count).IsEqualTo(2);
        await Assert.That(col3.Count).IsEqualTo(2);
    }

    [Test]
    public async Task ColumnDistribution_LargeGroupBalancedBySmallGroups()
    {
        // One large group (40 skills) should go in one column,
        // smaller groups should fill the other columns
        var groups = new List<SkillGroupNode>
        {
            new() { GroupName = "Big", SkillCount = 40, GroupSp = 1000000, Skills = [] },
            new() { GroupName = "Small1", SkillCount = 5, GroupSp = 50000, Skills = [] },
            new() { GroupName = "Small2", SkillCount = 5, GroupSp = 50000, Skills = [] },
            new() { GroupName = "Small3", SkillCount = 5, GroupSp = 50000, Skills = [] },
        };

        var (col1, col2, col3) = DistributeTestGroups(groups);

        // Big group takes one column, smalls distribute across others
        var totalGroups = col1.Count + col2.Count + col3.Count;
        await Assert.That(totalGroups).IsEqualTo(4);

        // No column should have more than 2 groups (big one fills a column)
        await Assert.That(col1.Count).IsLessThanOrEqualTo(2);
        await Assert.That(col2.Count).IsLessThanOrEqualTo(2);
        await Assert.That(col3.Count).IsLessThanOrEqualTo(2);
    }

    [Test]
    public async Task ColumnDistribution_EmptyList_AllColumnsEmpty()
    {
        var (col1, col2, col3) = DistributeTestGroups([]);

        await Assert.That(col1.Count).IsEqualTo(0);
        await Assert.That(col2.Count).IsEqualTo(0);
        await Assert.That(col3.Count).IsEqualTo(0);
    }

    [Test]
    public async Task ColumnDistribution_SingleGroup_GoesToFirstColumn()
    {
        var groups = new List<SkillGroupNode>
        {
            new() { GroupName = "Only", SkillCount = 10, GroupSp = 100000, Skills = [] },
        };

        var (col1, col2, col3) = DistributeTestGroups(groups);

        await Assert.That(col1.Count).IsEqualTo(1);
        await Assert.That(col2.Count).IsEqualTo(0);
        await Assert.That(col3.Count).IsEqualTo(0);
    }

    /// <summary>
    /// Mirrors the ViewModel's DistributeAcrossColumns logic for testing.
    /// </summary>
    private static (List<SkillGroupNode> Col1, List<SkillGroupNode> Col2, List<SkillGroupNode> Col3) DistributeTestGroups(
        List<SkillGroupNode> groups)
    {
        const int columnCount = 3;
        var columns = new List<List<SkillGroupNode>>(columnCount);
        for (var i = 0; i < columnCount; i++)
            columns.Add([]);

        var columnHeights = new int[columnCount];
        foreach (var group in groups)
        {
            var shortestCol = 0;
            for (var i = 1; i < columnCount; i++)
            {
                if (columnHeights[i] < columnHeights[shortestCol])
                    shortestCol = i;
            }
            columns[shortestCol].Add(group);
            columnHeights[shortestCol] += 40 + group.SkillCount * 28;
        }

        return (columns[0], columns[1], columns[2]);
    }

    // --- Magic 14 placeholder injection ---

    [Test]
    public async Task Magic14Filter_InjectsPlaceholdersForUntrainedSkills()
    {
        // Simulate: character has only 2 of the 14 trained
        var trainedSkills = new List<CharacterSkillRow>
        {
            CreateSkillRow(skillName: "CPU Management", groupName: "Engineering", activeLevel: 5, skillpoints: 256_000),
            CreateSkillRow(skillName: "Navigation", groupName: "Navigation", activeLevel: 4, skillpoints: 181_000),
            CreateSkillRow(skillName: "Caldari Frigate", groupName: "Spaceship Command", activeLevel: 5, skillpoints: 256_000),
        };

        // Apply the same logic as ApplyFilters when ShowMagic14Only is true
        var filtered = trainedSkills.Where(s => CharacterProfileViewModel.Magic14Skills.Contains(s.SkillName)).ToList();
        var presentSkills = new HashSet<string>(filtered.Select(s => s.SkillName), StringComparer.OrdinalIgnoreCase);

        foreach (var (skillName, groupName) in CharacterProfileViewModel.Magic14SkillGroups)
        {
            if (!presentSkills.Contains(skillName))
            {
                filtered.Add(new CharacterSkillRow
                {
                    SkillName = skillName,
                    GroupName = groupName,
                    GroupId = 0,
                    ActiveLevel = 0,
                    TrainedLevel = 0,
                    Skillpoints = 0
                });
            }
        }

        // Should have all 14
        await Assert.That(filtered.Count).IsEqualTo(14);

        // Trained ones should keep their levels
        var cpuMgmt = filtered.First(s => s.SkillName == "CPU Management");
        await Assert.That(cpuMgmt.ActiveLevel).IsEqualTo(5);

        // Untrained ones should be level 0
        var shieldOp = filtered.First(s => s.SkillName == "Shield Operation");
        await Assert.That(shieldOp.ActiveLevel).IsEqualTo(0);
        await Assert.That(shieldOp.GroupName).IsEqualTo("Shields");

        // Non-Magic 14 skill should NOT be included
        await Assert.That(filtered.Any(s => s.SkillName == "Caldari Frigate")).IsFalse();
    }

    [Test]
    public async Task Magic14Filter_NoPlaceholdersWhenAllTrained()
    {
        // All 14 trained
        var trainedSkills = CharacterProfileViewModel.Magic14SkillGroups
            .Select(kvp => CreateSkillRow(skillName: kvp.Key, groupName: kvp.Value, activeLevel: 4))
            .ToList();

        var filtered = trainedSkills.Where(s => CharacterProfileViewModel.Magic14Skills.Contains(s.SkillName)).ToList();
        var presentSkills = new HashSet<string>(filtered.Select(s => s.SkillName), StringComparer.OrdinalIgnoreCase);

        foreach (var (skillName, groupName) in CharacterProfileViewModel.Magic14SkillGroups)
        {
            if (!presentSkills.Contains(skillName))
            {
                filtered.Add(new CharacterSkillRow
                {
                    SkillName = skillName,
                    GroupName = groupName,
                    GroupId = 0,
                    ActiveLevel = 0,
                    TrainedLevel = 0,
                    Skillpoints = 0
                });
            }
        }

        await Assert.That(filtered.Count).IsEqualTo(14);
        // All should have level 4 (no placeholders injected)
        await Assert.That(filtered.All(s => s.ActiveLevel == 4)).IsTrue();
    }

    // --- Helper ---

    private static CharacterSkillRow CreateSkillRow(
        string skillName = "Test Skill",
        string groupName = "Test Group",
        int activeLevel = 3,
        int trainedLevel = 3,
        long skillpoints = 100_000)
    {
        return new CharacterSkillRow
        {
            SkillName = skillName,
            GroupName = groupName,
            GroupId = 1,
            ActiveLevel = activeLevel,
            TrainedLevel = trainedLevel,
            Skillpoints = skillpoints
        };
    }
}
