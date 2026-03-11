using EveOnline.Core.Ids;
using EveOnline.Industry.Domain.Aggregates;

namespace EveOnline.Industry.Tests.Unit;

public class BlueprintTests
{
    private static readonly TypeId BlueprintTypeId = new(11399); // Drake Blueprint
    private static readonly ActivityId ManufacturingId = new(1);
    private static readonly ActivityId ResearchMEId = new(3);

    // --- Constructor ---

    [Test]
    public async Task Constructor_SetsIdAndMaxProductionLimit()
    {
        var bp = new Blueprint(BlueprintTypeId, maxProductionLimit: 10);
        await Assert.That(bp.Id).IsEqualTo(BlueprintTypeId);
        await Assert.That(bp.MaxProductionLimit).IsEqualTo(10);
    }

    [Test]
    public async Task Constructor_NullMaxProductionLimit()
    {
        var bp = new Blueprint(BlueprintTypeId, maxProductionLimit: null);
        await Assert.That(bp.MaxProductionLimit).IsNull();
    }

    // --- AddActivity ---

    [Test]
    public async Task AddActivity_CreatesAndAddsActivity()
    {
        var bp = new Blueprint(BlueprintTypeId, 10);
        var activity = bp.AddActivity(ManufacturingId, TimeSpan.FromSeconds(12000));

        await Assert.That(bp.BlueprintActivities).HasCount().EqualTo(1);
        await Assert.That(activity.Id).IsEqualTo(ManufacturingId);
        await Assert.That(activity.BlueprintId).IsEqualTo(BlueprintTypeId);
        await Assert.That(activity.CompletionTime).IsEqualTo(TimeSpan.FromSeconds(12000));
    }

    [Test]
    public async Task AddActivity_MultipleActivities_AllAdded()
    {
        var bp = new Blueprint(BlueprintTypeId, 10);
        bp.AddActivity(ManufacturingId, TimeSpan.FromSeconds(12000));
        bp.AddActivity(ResearchMEId, TimeSpan.FromSeconds(6000));

        await Assert.That(bp.BlueprintActivities).HasCount().EqualTo(2);
    }

    [Test]
    public async Task AddActivity_NullCompletionTime()
    {
        var bp = new Blueprint(BlueprintTypeId, 10);
        var activity = bp.AddActivity(ManufacturingId, null);

        await Assert.That(activity.CompletionTime).IsNull();
    }

    // --- BlueprintActivity.AddProduct ---

    [Test]
    public async Task AddProduct_AddsToProductsCollection()
    {
        var bp = new Blueprint(BlueprintTypeId, 10);
        var activity = bp.AddActivity(ManufacturingId, TimeSpan.FromSeconds(12000));
        activity.Products = new List<BlueprintTypeEntity>();

        var productTypeId = new TypeId(24690); // Drake
        activity.AddProduct(productTypeId, 1);

        await Assert.That(activity.Products).HasCount().EqualTo(1);
        await Assert.That(activity.Products.First().Id).IsEqualTo(productTypeId);
        await Assert.That(activity.Products.First().Quantity).IsEqualTo(1);
    }

    // --- BlueprintActivity.AddMaterialRequirement ---

    [Test]
    public async Task AddMaterialRequirement_AddsToMaterialsCollection()
    {
        var bp = new Blueprint(BlueprintTypeId, 10);
        var activity = bp.AddActivity(ManufacturingId, TimeSpan.FromSeconds(12000));
        activity.RequiredMaterials = new List<BlueprintTypeEntity>();

        var tritaniumId = new TypeId(34);
        activity.AddMaterialRequirement(tritaniumId, 1_500_000);

        await Assert.That(activity.RequiredMaterials).HasCount().EqualTo(1);
        await Assert.That(activity.RequiredMaterials.First().Id).IsEqualTo(tritaniumId);
        await Assert.That(activity.RequiredMaterials.First().Quantity).IsEqualTo(1_500_000);
    }

    // --- BlueprintActivity.AddSkillRequirement ---

    [Test]
    public async Task AddSkillRequirement_AddsToSkillsCollection()
    {
        var bp = new Blueprint(BlueprintTypeId, 10);
        var activity = bp.AddActivity(ManufacturingId, TimeSpan.FromSeconds(12000));
        activity.RequiredSkills = new List<SkillRequirement>();

        var skillId = new TypeId(3380); // Industry
        activity.AddSkillRequirement(skillId, 4);

        await Assert.That(activity.RequiredSkills).HasCount().EqualTo(1);
        await Assert.That(activity.RequiredSkills.First().Id).IsEqualTo(skillId);
        await Assert.That(activity.RequiredSkills.First().RequiredLevel).IsEqualTo(4);
    }

    // --- BlueprintActivity.SetSuccessProbability ---

    [Test]
    public async Task SetSuccessProbability_SetsProbability()
    {
        var bp = new Blueprint(BlueprintTypeId, 10);
        var activity = bp.AddActivity(ManufacturingId, TimeSpan.FromSeconds(12000));

        activity.SetSuccessProbability(0.34f);

        await Assert.That(activity.Probability).IsNotNull();
        await Assert.That(activity.Probability!.SuccessProbability).IsEqualTo(0.34f);
    }

    [Test]
    public async Task SetSuccessProbability_AlreadySet_OverwritesValue()
    {
        var bp = new Blueprint(BlueprintTypeId, 10);
        var activity = bp.AddActivity(ManufacturingId, TimeSpan.FromSeconds(12000));

        activity.SetSuccessProbability(0.34f);
        activity.SetSuccessProbability(0.50f);

        await Assert.That(activity.Probability!.SuccessProbability).IsEqualTo(0.50f);
    }

    [Test]
    public async Task Probability_DefaultsToNull()
    {
        var bp = new Blueprint(BlueprintTypeId, 10);
        var activity = bp.AddActivity(ManufacturingId, TimeSpan.FromSeconds(12000));
        await Assert.That(activity.Probability).IsNull();
    }
}
