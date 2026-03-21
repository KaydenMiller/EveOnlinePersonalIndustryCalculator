using EveOnline.Core.Ids;
using EveOnline.Industry.Domain.Aggregates.Asset;
using EveOnline.Industry.Domain.ValueObjects;
using NodaTime;

namespace EveOnline.Industry.Tests.Unit;

// --- MaterialRequirement value object ---

public class MaterialRequirementTests
{
    [Test]
    public async Task Deficit_WhenOnHandExceedsRequired_ReturnsZero()
    {
        var req = new MaterialRequirement(TypeId: 34, TypeName: "Tritanium", QuantityRequired: 100, QuantityOnHand: 150);
        await Assert.That(req.Deficit).IsEqualTo(0);
    }

    [Test]
    public async Task Deficit_WhenOnHandBelowRequired_ReturnsShortfall()
    {
        var req = new MaterialRequirement(TypeId: 34, TypeName: "Tritanium", QuantityRequired: 500, QuantityOnHand: 200);
        await Assert.That(req.Deficit).IsEqualTo(300);
    }

    [Test]
    public async Task Deficit_WhenOnHandIsZero_ReturnsFullRequired()
    {
        var req = new MaterialRequirement(TypeId: 34, TypeName: "Tritanium", QuantityRequired: 1000, QuantityOnHand: 0);
        await Assert.That(req.Deficit).IsEqualTo(1000);
    }

    [Test]
    public async Task IsSatisfied_WhenOnHandEqualsRequired_ReturnsTrue()
    {
        var req = new MaterialRequirement(TypeId: 34, TypeName: "Tritanium", QuantityRequired: 100, QuantityOnHand: 100);
        await Assert.That(req.IsSatisfied).IsTrue();
    }

    [Test]
    public async Task IsSatisfied_WhenOnHandBelowRequired_ReturnsFalse()
    {
        var req = new MaterialRequirement(TypeId: 34, TypeName: "Tritanium", QuantityRequired: 100, QuantityOnHand: 99);
        await Assert.That(req.IsSatisfied).IsFalse();
    }

    [Test]
    public async Task FulfillmentPercent_WhenHalfFulfilled_Returns50()
    {
        var req = new MaterialRequirement(TypeId: 34, TypeName: "Tritanium", QuantityRequired: 200, QuantityOnHand: 100);
        await Assert.That(req.FulfillmentPercent).IsEqualTo(50.0);
    }

    [Test]
    public async Task FulfillmentPercent_WhenOverFulfilled_CapsAt100()
    {
        var req = new MaterialRequirement(TypeId: 34, TypeName: "Tritanium", QuantityRequired: 100, QuantityOnHand: 999);
        await Assert.That(req.FulfillmentPercent).IsEqualTo(100.0);
    }

    [Test]
    public async Task FulfillmentPercent_WhenRequiredIsZero_Returns100()
    {
        var req = new MaterialRequirement(TypeId: 34, TypeName: "Tritanium", QuantityRequired: 0, QuantityOnHand: 0);
        await Assert.That(req.FulfillmentPercent).IsEqualTo(100.0);
    }
}

// --- CharacterAsset entity ---

public class CharacterAssetTests
{
    [Test]
    public async Task CharacterAsset_DefaultConstructor_HasZeroItemId()
    {
        var asset = new CharacterAsset();
        await Assert.That(asset.ItemId).IsEqualTo(0L);
    }

    [Test]
    public async Task CharacterAsset_WithItemId_ItemIdIsSet()
    {
        var asset = new CharacterAsset(itemId: 1_000_000_001L);
        await Assert.That(asset.ItemId).IsEqualTo(1_000_000_001L);
    }

    [Test]
    public async Task CharacterAsset_Properties_CanBeAssigned()
    {
        var now = SystemClock.Instance.GetCurrentInstant();
        var characterId = (CharacterId)12345L;

        var asset = new CharacterAsset(999L)
        {
            CharacterId = characterId,
            TypeId = 34,
            LocationId = 60003760L,
            LocationFlag = "Hangar",
            LocationType = "station",
            Quantity = 1000,
            IsSingleton = false,
            TypeName = "Tritanium",
            Volume = 0.01,
            SyncedAt = now
        };

        await Assert.That(asset.CharacterId).IsEqualTo(characterId);
        await Assert.That(asset.TypeId).IsEqualTo(34);
        await Assert.That(asset.TypeName).IsEqualTo("Tritanium");
        await Assert.That(asset.Quantity).IsEqualTo(1000);
        await Assert.That(asset.IsSingleton).IsFalse();
        await Assert.That(asset.LocationFlag).IsEqualTo("Hangar");
        await Assert.That(asset.SyncedAt).IsEqualTo(now);
    }

    [Test]
    public async Task CharacterAsset_Singleton_CanHaveLocationName()
    {
        var asset = new CharacterAsset(888L)
        {
            IsSingleton = true,
            TypeName = "Raven",
            LocationName = "My Raven"
        };

        await Assert.That(asset.IsSingleton).IsTrue();
        await Assert.That(asset.LocationName).IsEqualTo("My Raven");
    }

    [Test]
    public async Task CharacterAsset_NonSingleton_LocationNameIsNull()
    {
        var asset = new CharacterAsset(777L)
        {
            IsSingleton = false,
            TypeName = "Tritanium"
        };

        await Assert.That(asset.LocationName).IsNull();
    }
}

// --- Name resolution batching ---

public class AssetNameBatchingTests
{
    [Test]
    public async Task BatchingLogic_1001Items_ProducesTwoBatches()
    {
        const int batchSize = 1000;
        var itemIds = Enumerable.Range(0, 1001).Select(i => (long)i).ToList();

        var batches = Enumerable.Range(0, (itemIds.Count + batchSize - 1) / batchSize)
            .Select(batchIndex => itemIds.Skip(batchIndex * batchSize).Take(batchSize).ToList())
            .ToList();

        await Assert.That(batches.Count).IsEqualTo(2);
        await Assert.That(batches[0].Count).IsEqualTo(1000);
        await Assert.That(batches[1].Count).IsEqualTo(1);
    }

    [Test]
    public async Task BatchingLogic_ExactlyOneBatch_ProducesOneBatch()
    {
        const int batchSize = 1000;
        var itemIds = Enumerable.Range(0, 1000).Select(i => (long)i).ToList();

        var batches = Enumerable.Range(0, (itemIds.Count + batchSize - 1) / batchSize)
            .Select(batchIndex => itemIds.Skip(batchIndex * batchSize).Take(batchSize).ToList())
            .ToList();

        await Assert.That(batches.Count).IsEqualTo(1);
        await Assert.That(batches[0].Count).IsEqualTo(1000);
    }

    [Test]
    public async Task BatchingLogic_EmptyList_ProducesNoBatches()
    {
        const int batchSize = 1000;
        var itemIds = new List<long>();

        var batches = Enumerable.Range(0, (itemIds.Count + batchSize - 1) / batchSize)
            .Select(batchIndex => itemIds.Skip(batchIndex * batchSize).Take(batchSize).ToList())
            .ToList();

        await Assert.That(batches.Count).IsEqualTo(0);
    }
}
