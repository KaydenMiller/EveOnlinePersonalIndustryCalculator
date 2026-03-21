using EveOnline.Industry.Domain.ValueObjects;

namespace EveOnline.Industry.Tests.Unit;

/// <summary>
/// Tests for BomLine.QuantityOnHand / Deficit / IsMaterialAvailable (Phase E availability features).
/// </summary>
public class BomLineAvailabilityTests
{
    private static BomLine MakeBomLine(long adjustedQty, long? onHand) => new BomLine
    {
        TypeId = 34,
        TypeName = "Tritanium",
        AdjustedQuantity = adjustedQty,
        QuantityOnHand = onHand
    };

    // --- QuantityOnHand null (inventory not loaded) ---

    [Test]
    public async Task Deficit_WhenInventoryNotLoaded_IsNull()
    {
        var line = MakeBomLine(adjustedQty: 100, onHand: null);
        await Assert.That(line.Deficit).IsNull();
    }

    [Test]
    public async Task IsMaterialAvailable_WhenInventoryNotLoaded_IsNull()
    {
        var line = MakeBomLine(adjustedQty: 100, onHand: null);
        await Assert.That(line.IsMaterialAvailable).IsNull();
    }

    // --- Fully satisfied ---

    [Test]
    public async Task Deficit_WhenExactlyMet_IsZero()
    {
        var line = MakeBomLine(adjustedQty: 500, onHand: 500);
        await Assert.That(line.Deficit).IsEqualTo(0);
    }

    [Test]
    public async Task Deficit_WhenOnHandExceeds_IsZero()
    {
        var line = MakeBomLine(adjustedQty: 100, onHand: 999);
        await Assert.That(line.Deficit).IsEqualTo(0);
    }

    [Test]
    public async Task IsMaterialAvailable_WhenExactlyMet_IsTrue()
    {
        var line = MakeBomLine(adjustedQty: 200, onHand: 200);
        await Assert.That(line.IsMaterialAvailable).IsEqualTo(true);
    }

    [Test]
    public async Task IsMaterialAvailable_WhenOnHandExceeds_IsTrue()
    {
        var line = MakeBomLine(adjustedQty: 100, onHand: 150);
        await Assert.That(line.IsMaterialAvailable).IsEqualTo(true);
    }

    // --- Deficit ---

    [Test]
    public async Task Deficit_WhenShortfall_ReturnsCorrectAmount()
    {
        var line = MakeBomLine(adjustedQty: 1000, onHand: 300);
        await Assert.That(line.Deficit).IsEqualTo(700);
    }

    [Test]
    public async Task Deficit_WhenZeroOnHand_ReturnsFullRequired()
    {
        var line = MakeBomLine(adjustedQty: 500, onHand: 0);
        await Assert.That(line.Deficit).IsEqualTo(500);
    }

    [Test]
    public async Task IsMaterialAvailable_WhenShortfall_IsFalse()
    {
        var line = MakeBomLine(adjustedQty: 1000, onHand: 999);
        await Assert.That(line.IsMaterialAvailable).IsEqualTo(false);
    }
}
