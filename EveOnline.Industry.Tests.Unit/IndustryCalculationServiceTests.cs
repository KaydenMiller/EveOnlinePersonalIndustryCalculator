using EveOnline.Industry.Domain.Services;
using EveOnline.Industry.Domain.ValueObjects;

namespace EveOnline.Industry.Tests.Unit;

public class IndustryCalculationServiceTests
{
    // --- CalculateAdjustedMaterials ---

    [Test]
    public async Task CalculateAdjustedMaterials_ME0_ReturnsBaseTimesRuns()
    {
        // Drake Blueprint: Tritanium base = 1,500,000 per run. ME0, 1 run, no bonuses.
        var result = IndustryCalculationService.CalculateAdjustedMaterials(
            baseQuantity: 1_500_000, runs: 1, meLevel: 0);

        await Assert.That(result).IsEqualTo(1_500_000);
    }

    [Test]
    public async Task CalculateAdjustedMaterials_ME10_ReducesByTenPercent()
    {
        // Drake Blueprint: Tritanium base = 1,500,000. ME10, 1 run.
        // Expected: ceil(1,500,000 * 1 * 0.90) = ceil(1,350,000) = 1,350,000
        var result = IndustryCalculationService.CalculateAdjustedMaterials(
            baseQuantity: 1_500_000, runs: 1, meLevel: 10);

        await Assert.That(result).IsEqualTo(1_350_000);
    }

    [Test]
    public async Task CalculateAdjustedMaterials_ME10_MultipleRuns()
    {
        // 10 runs of Drake, Tritanium ME10
        // Expected: max(10, ceil(1,500,000 * 10 * 0.90)) = max(10, 13,500,000) = 13,500,000
        var result = IndustryCalculationService.CalculateAdjustedMaterials(
            baseQuantity: 1_500_000, runs: 10, meLevel: 10);

        await Assert.That(result).IsEqualTo(13_500_000);
    }

    [Test]
    public async Task CalculateAdjustedMaterials_SmallQuantity_MinimumIsRuns()
    {
        // Base quantity 1, ME10, 5 runs
        // Expected: max(5, ceil(1 * 5 * 0.90)) = max(5, ceil(4.5)) = max(5, 5) = 5
        var result = IndustryCalculationService.CalculateAdjustedMaterials(
            baseQuantity: 1, runs: 5, meLevel: 10);

        await Assert.That(result).IsEqualTo(5);
    }

    [Test]
    public async Task CalculateAdjustedMaterials_WithFacilityBonus()
    {
        // Raitaru ME bonus: 0.99. ME10, 1 run, base 1000.
        // Expected: max(1, ceil(1000 * 1 * 0.90 * 0.99)) = ceil(891.0) = 891
        var result = IndustryCalculationService.CalculateAdjustedMaterials(
            baseQuantity: 1000, runs: 1, meLevel: 10, facilityMeBonus: 0.99);

        await Assert.That(result).IsEqualTo(891);
    }

    [Test]
    public async Task CalculateAdjustedMaterials_WithFacilityAndRigBonus()
    {
        // Raitaru + T1 rig in highsec: facility 0.99, rig = 1 - 0.02 = 0.98
        // ME10, 1 run, base 1000.
        // Expected: max(1, ceil(1000 * 0.90 * 0.99 * 0.98)) = ceil(873.18) = 874
        var rigMe = new RigBonus(0.02, 0.20).GetMaterialMultiplier(SecurityLevel.Highsec);
        var result = IndustryCalculationService.CalculateAdjustedMaterials(
            baseQuantity: 1000, runs: 1, meLevel: 10, facilityMeBonus: 0.99, rigMeBonus: rigMe);

        await Assert.That(result).IsEqualTo(874);
    }

    [Test]
    public async Task CalculateAdjustedMaterials_ZeroRuns_ReturnsZero()
    {
        var result = IndustryCalculationService.CalculateAdjustedMaterials(
            baseQuantity: 1000, runs: 0, meLevel: 10);

        await Assert.That(result).IsEqualTo(0);
    }

    [Test]
    public async Task CalculateAdjustedMaterials_ZeroBaseQuantity_ReturnsZero()
    {
        var result = IndustryCalculationService.CalculateAdjustedMaterials(
            baseQuantity: 0, runs: 5, meLevel: 10);

        await Assert.That(result).IsEqualTo(0);
    }

    // --- CalculateJobTime ---

    [Test]
    public async Task CalculateJobTime_TE0_ReturnsBaseTimesRuns()
    {
        var baseTime = TimeSpan.FromSeconds(12000); // Drake manufacturing
        var result = IndustryCalculationService.CalculateJobTime(baseTime, runs: 1, teLevel: 0);

        await Assert.That(result.TotalSeconds).IsEqualTo(12000);
    }

    [Test]
    public async Task CalculateJobTime_TE20_ReducesByTwentyPercent()
    {
        var baseTime = TimeSpan.FromSeconds(12000);
        var result = IndustryCalculationService.CalculateJobTime(baseTime, runs: 1, teLevel: 20);

        // 12000 * 0.80 = 9600
        await Assert.That(result.TotalSeconds).IsEqualTo(9600);
    }

    [Test]
    public async Task CalculateJobTime_WithFacilityBonus()
    {
        var baseTime = TimeSpan.FromSeconds(12000);
        // Raitaru time bonus: 0.85 (15% faster)
        var result = IndustryCalculationService.CalculateJobTime(
            baseTime, runs: 1, teLevel: 20, facilityTimeBonus: 0.85);

        // 12000 * 0.80 * 0.85 = 8160
        await Assert.That(result.TotalSeconds).IsEqualTo(8160);
    }

    [Test]
    public async Task CalculateJobTime_MultipleRuns()
    {
        var baseTime = TimeSpan.FromSeconds(12000);
        var result = IndustryCalculationService.CalculateJobTime(baseTime, runs: 5, teLevel: 20);

        // 12000 * 5 * 0.80 = 48000
        await Assert.That(result.TotalSeconds).IsEqualTo(48000);
    }

    [Test]
    public async Task CalculateJobTime_ZeroRuns_ReturnsZero()
    {
        var baseTime = TimeSpan.FromSeconds(12000);
        var result = IndustryCalculationService.CalculateJobTime(baseTime, runs: 0, teLevel: 20);

        await Assert.That(result).IsEqualTo(TimeSpan.Zero);
    }

    // --- CalculateJobCost ---

    [Test]
    public async Task CalculateJobCost_BasicCalculation()
    {
        // Estimated value 10M, system cost index 0.05, 1 run, no tax
        var result = IndustryCalculationService.CalculateJobCost(
            estimatedItemValue: 10_000_000, systemCostIndex: 0.05, runs: 1);

        // 10,000,000 * 0.05 * 1 * 1.0 = 500,000
        await Assert.That(result).IsEqualTo(500_000);
    }

    [Test]
    public async Task CalculateJobCost_WithFacilityTax()
    {
        // NPC Station: 10% tax → taxRate = 1.10
        var result = IndustryCalculationService.CalculateJobCost(
            estimatedItemValue: 10_000_000, systemCostIndex: 0.05, runs: 1, facilityTaxRate: 1.10);

        // 10,000,000 * 0.05 * 1 * 1.10 = 550,000
        await Assert.That(result).IsEqualTo(550_000);
    }

    [Test]
    public async Task CalculateJobCost_MultipleRuns()
    {
        var result = IndustryCalculationService.CalculateJobCost(
            estimatedItemValue: 10_000_000, systemCostIndex: 0.05, runs: 10);

        // 10,000,000 * 0.05 * 10 * 1.0 = 5,000,000
        await Assert.That(result).IsEqualTo(5_000_000);
    }

    [Test]
    public async Task CalculateJobCost_ZeroRuns_ReturnsZero()
    {
        var result = IndustryCalculationService.CalculateJobCost(
            estimatedItemValue: 10_000_000, systemCostIndex: 0.05, runs: 0);

        await Assert.That(result).IsEqualTo(0);
    }

    // --- CalculateInventionProbability ---

    [Test]
    public async Task CalculateInventionProbability_NoModifiers_ReturnsBase()
    {
        // Standard T2 invention probability: 34%
        var result = IndustryCalculationService.CalculateInventionProbability(0.34);

        await Assert.That(result).IsEqualTo(0.34);
    }

    [Test]
    public async Task CalculateInventionProbability_WithEncryptor()
    {
        // Accelerant Decryptor: +20% modifier
        var result = IndustryCalculationService.CalculateInventionProbability(0.34, encryptorModifier: 0.20);

        // 0.34 * 1.20 = 0.408
        await Assert.That(Math.Abs(result - 0.408)).IsLessThan(0.001);
    }

    [Test]
    public async Task CalculateInventionProbability_Clamped()
    {
        // Edge case: modifiers push over 1.0
        var result = IndustryCalculationService.CalculateInventionProbability(0.90, encryptorModifier: 0.5);

        await Assert.That(result).IsEqualTo(1.0);
    }

    [Test]
    public async Task CalculateInventionProbability_NegativeResult_ClampedToZero()
    {
        var result = IndustryCalculationService.CalculateInventionProbability(0.34, encryptorModifier: -2.0);

        await Assert.That(result).IsEqualTo(0.0);
    }

    // --- CalculateExpectedInventionAttempts ---

    [Test]
    public async Task CalculateExpectedInventionAttempts_34Percent()
    {
        var result = IndustryCalculationService.CalculateExpectedInventionAttempts(0.34);

        // ceil(1 / 0.34) = ceil(2.94) = 3
        await Assert.That(result).IsEqualTo(3);
    }

    [Test]
    public async Task CalculateExpectedInventionAttempts_ZeroProbability()
    {
        var result = IndustryCalculationService.CalculateExpectedInventionAttempts(0.0);

        await Assert.That(double.IsPositiveInfinity(result)).IsTrue();
    }

    // --- CalculateAdjustedMaterialsPerRun ---

    [Test]
    public async Task CalculateAdjustedMaterialsPerRun_ME10()
    {
        // Drake Tritanium: 1,500,000 base. ME10.
        // Expected: max(1, ceil(1,500,000 * 0.90)) = 1,350,000
        var result = IndustryCalculationService.CalculateAdjustedMaterialsPerRun(
            baseQuantity: 1_500_000, meLevel: 10);

        await Assert.That(result).IsEqualTo(1_350_000);
    }

    [Test]
    public async Task CalculateAdjustedMaterialsPerRun_SmallQuantity_MinimumOne()
    {
        // Base = 1, ME10: ceil(1 * 0.90) = 1 (minimum)
        var result = IndustryCalculationService.CalculateAdjustedMaterialsPerRun(
            baseQuantity: 1, meLevel: 10);

        await Assert.That(result).IsEqualTo(1);
    }

    // --- FacilityProfile ---

    [Test]
    public async Task FacilityProfile_NpcStation_NoBonuses()
    {
        var facility = FacilityProfile.NpcStation();

        await Assert.That(facility.MeMultiplier).IsEqualTo(1.0);
        await Assert.That(facility.TimeMultiplier).IsEqualTo(1.0);
        await Assert.That(facility.CostMultiplier).IsEqualTo(1.0);
        await Assert.That(facility.TaxMultiplier).IsEqualTo(1.10);
    }

    [Test]
    public async Task FacilityProfile_Raitaru_CorrectBonuses()
    {
        var facility = FacilityProfile.Raitaru();

        await Assert.That(Math.Abs(facility.MeMultiplier - 0.99)).IsLessThan(0.001);
        await Assert.That(Math.Abs(facility.TimeMultiplier - 0.85)).IsLessThan(0.001);
        await Assert.That(Math.Abs(facility.CostMultiplier - 0.97)).IsLessThan(0.001);
        await Assert.That(Math.Abs(facility.TaxMultiplier - 1.0)).IsLessThan(0.001);
    }

    [Test]
    public async Task FacilityProfile_Sotiyo_BestBonuses()
    {
        var facility = FacilityProfile.Sotiyo();

        await Assert.That(Math.Abs(facility.MeMultiplier - 0.99)).IsLessThan(0.001);
        await Assert.That(Math.Abs(facility.TimeMultiplier - 0.70)).IsLessThan(0.001);
        await Assert.That(Math.Abs(facility.CostMultiplier - 0.95)).IsLessThan(0.001);
    }

    // --- RigBonus ---

    [Test]
    public async Task RigBonus_None_NoReduction()
    {
        var rig = RigBonus.None;

        await Assert.That(rig.GetMaterialMultiplier(SecurityLevel.Highsec)).IsEqualTo(1.0);
        await Assert.That(rig.GetTimeMultiplier(SecurityLevel.Highsec)).IsEqualTo(1.0);
    }

    [Test]
    public async Task RigBonus_T1_Highsec()
    {
        var rig = RigBonus.T1;

        // ME: 1 - 0.02 * 1.0 = 0.98
        await Assert.That(Math.Abs(rig.GetMaterialMultiplier(SecurityLevel.Highsec) - 0.98)).IsLessThan(0.001);
        // TE: 1 - 0.20 * 1.0 = 0.80
        await Assert.That(Math.Abs(rig.GetTimeMultiplier(SecurityLevel.Highsec) - 0.80)).IsLessThan(0.001);
    }

    [Test]
    public async Task RigBonus_T1_Nullsec()
    {
        var rig = RigBonus.T1;

        // ME: 1 - 0.02 * 2.1 = 0.958
        await Assert.That(Math.Abs(rig.GetMaterialMultiplier(SecurityLevel.Nullsec) - 0.958)).IsLessThan(0.001);
        // TE: 1 - 0.20 * 2.1 = 0.58
        await Assert.That(Math.Abs(rig.GetTimeMultiplier(SecurityLevel.Nullsec) - 0.58)).IsLessThan(0.001);
    }

    [Test]
    public async Task RigBonus_T2_Lowsec()
    {
        var rig = RigBonus.T2;

        // ME: 1 - 0.024 * 1.9 = 0.9544
        await Assert.That(Math.Abs(rig.GetMaterialMultiplier(SecurityLevel.Lowsec) - 0.9544)).IsLessThan(0.001);
        // TE: 1 - 0.24 * 1.9 = 0.544
        await Assert.That(Math.Abs(rig.GetTimeMultiplier(SecurityLevel.Lowsec) - 0.544)).IsLessThan(0.001);
    }

    // --- BlueprintBuildResult.FlattenBom ---

    [Test]
    public async Task FlattenBom_EmptyTree_ReturnsEmpty()
    {
        var result = BlueprintBuildResult.FlattenBom([]);

        await Assert.That(result).HasCount().EqualTo(0);
    }

    [Test]
    public async Task FlattenBom_FlatList_ReturnsSameOrder()
    {
        var lines = new List<BomLine>
        {
            new() { TypeId = 34, TypeName = "Tritanium" },
            new() { TypeId = 35, TypeName = "Pyerite" }
        };

        var result = BlueprintBuildResult.FlattenBom(lines);

        await Assert.That(result).HasCount().EqualTo(2);
        await Assert.That(result[0].TypeId).IsEqualTo(34);
        await Assert.That(result[1].TypeId).IsEqualTo(35);
    }

    [Test]
    public async Task FlattenBom_NestedTree_DepthFirstOrder()
    {
        var lines = new List<BomLine>
        {
            new()
            {
                TypeId = 100, TypeName = "Component",
                Children = [
                    new() { TypeId = 34, TypeName = "Tritanium" },
                    new() { TypeId = 35, TypeName = "Pyerite" }
                ]
            },
            new() { TypeId = 36, TypeName = "Mexallon" }
        };

        var result = BlueprintBuildResult.FlattenBom(lines);

        await Assert.That(result).HasCount().EqualTo(4);
        await Assert.That(result[0].TypeId).IsEqualTo(100); // Component
        await Assert.That(result[1].TypeId).IsEqualTo(34);  // Tritanium (child)
        await Assert.That(result[2].TypeId).IsEqualTo(35);  // Pyerite (child)
        await Assert.That(result[3].TypeId).IsEqualTo(36);  // Mexallon (sibling)
    }
}
