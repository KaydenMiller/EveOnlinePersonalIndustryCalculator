using EveOnline.Industry.Services;

namespace EveOnline.Industry.Tests.Unit;

public class HaulingRateServiceTests
{
    private static HaulingRoute CreateRoute(
        double perM3Rate = 500,
        double minimumRate = 10_000,
        double? fullLoadRate = null,
        double? fullLoadCapacityM3 = null)
    {
        return new HaulingRoute(
            "test-route", "Jita", "Amarr",
            minimumRate, perM3Rate,
            fullLoadRate, fullLoadCapacityM3);
    }

    // --- EffectiveFullLoadPerM3 ---

    [Test]
    public async Task EffectiveFullLoadPerM3_WithValidValues_ReturnsRatePerM3()
    {
        var route = CreateRoute(fullLoadRate: 50_000, fullLoadCapacityM3: 100_000);
        await Assert.That(route.EffectiveFullLoadPerM3).IsEqualTo(0.5);
    }

    [Test]
    public async Task EffectiveFullLoadPerM3_WithNoFullLoadRate_ReturnsNull()
    {
        var route = CreateRoute(fullLoadRate: null, fullLoadCapacityM3: 100_000);
        await Assert.That(route.EffectiveFullLoadPerM3).IsNull();
    }

    [Test]
    public async Task EffectiveFullLoadPerM3_WithZeroCapacity_ReturnsNull()
    {
        var route = CreateRoute(fullLoadRate: 50_000, fullLoadCapacityM3: 0);
        await Assert.That(route.EffectiveFullLoadPerM3).IsNull();
    }

    [Test]
    public async Task EffectiveFullLoadPerM3_WithNullCapacity_ReturnsNull()
    {
        var route = CreateRoute(fullLoadRate: 50_000, fullLoadCapacityM3: null);
        await Assert.That(route.EffectiveFullLoadPerM3).IsNull();
    }

    // --- CalculatePerUnitCost ---

    [Test]
    public async Task CalculatePerUnitCost_NoFullLoad_ReturnsPerM3Cost()
    {
        var route = CreateRoute(perM3Rate: 500);
        var cost = HaulingRateService.CalculatePerUnitCost(route, 10.0);
        await Assert.That(cost).IsEqualTo(5_000);
    }

    [Test]
    public async Task CalculatePerUnitCost_FullLoadCheaper_ReturnsFullLoadCost()
    {
        // Per m³: 500 * 10 = 5000
        // Full load effective: 50000/100000 * 10 = 5.0 → cheaper
        var route = CreateRoute(perM3Rate: 500, fullLoadRate: 50_000, fullLoadCapacityM3: 100_000);
        var cost = HaulingRateService.CalculatePerUnitCost(route, 10.0);
        await Assert.That(cost).IsEqualTo(5.0);
    }

    [Test]
    public async Task CalculatePerUnitCost_PerM3Cheaper_ReturnsPerM3Cost()
    {
        // Per m³: 1 * 10 = 10
        // Full load effective: 50000/100000 * 10 = 5.0 → full load is cheaper
        // But let's make per-m3 cheaper:
        // Per m³: 0.1 * 10 = 1.0
        // Full load effective: 50000/100000 * 10 = 5.0
        var route = CreateRoute(perM3Rate: 0.1, fullLoadRate: 50_000, fullLoadCapacityM3: 100_000);
        var cost = HaulingRateService.CalculatePerUnitCost(route, 10.0);
        await Assert.That(cost).IsEqualTo(1.0);
    }

    [Test]
    public async Task CalculatePerUnitCost_ZeroVolume_ReturnsZero()
    {
        var route = CreateRoute(perM3Rate: 500);
        var cost = HaulingRateService.CalculatePerUnitCost(route, 0);
        await Assert.That(cost).IsEqualTo(0);
    }

    // --- CalculateTotalTransportCost ---

    [Test]
    public async Task CalculateTotalTransportCost_BasicPerM3_ReturnsPerM3Cost()
    {
        var route = CreateRoute(perM3Rate: 500, minimumRate: 0);
        var (cost, rateType) = HaulingRateService.CalculateTotalTransportCost(route, 10.0, 5);
        // 10.0 * 5 = 50 m³, 500 * 50 = 25000
        await Assert.That(cost).IsEqualTo(25_000);
        await Assert.That(rateType).IsEqualTo(TransportRateType.PerM3);
    }

    [Test]
    public async Task CalculateTotalTransportCost_MinimumRateFloor_ReturnsMinimum()
    {
        var route = CreateRoute(perM3Rate: 1, minimumRate: 10_000);
        var (cost, rateType) = HaulingRateService.CalculateTotalTransportCost(route, 1.0, 5);
        // 1 * 5 = 5 m³, 1 * 5 = 5 ISK < 10000 minimum
        await Assert.That(cost).IsEqualTo(10_000);
        await Assert.That(rateType).IsEqualTo(TransportRateType.Minimum);
    }

    [Test]
    public async Task CalculateTotalTransportCost_FullLoadCheaper_ReturnsFullLoad()
    {
        // Per m³: 500 * 100 * 10 = 500_000
        // Full load: ceil(1000/60000) * 20_000 = 1 * 20_000 = 20_000
        var route = CreateRoute(perM3Rate: 500, minimumRate: 0, fullLoadRate: 20_000, fullLoadCapacityM3: 60_000);
        var (cost, rateType) = HaulingRateService.CalculateTotalTransportCost(route, 100.0, 10);
        await Assert.That(cost).IsEqualTo(20_000);
        await Assert.That(rateType).IsEqualTo(TransportRateType.FullLoad);
    }

    [Test]
    public async Task CalculateTotalTransportCost_FullLoadNotCheaper_ReturnsPerM3()
    {
        // Per m³: 1 * 1 * 1 = 1, but minimum 10000
        // Full load: ceil(1/60000) * 100_000 = 1 * 100_000 = 100_000
        var route = CreateRoute(perM3Rate: 1, minimumRate: 10_000, fullLoadRate: 100_000, fullLoadCapacityM3: 60_000);
        var (cost, rateType) = HaulingRateService.CalculateTotalTransportCost(route, 1.0, 1);
        // Per m³ raw: 1*1*1 = 1, but minimum floor → 10_000
        // Full load: ceil(1/60000) * 100_000 = 100_000
        // 10_000 < 100_000, so minimum wins
        await Assert.That(cost).IsEqualTo(10_000);
        await Assert.That(rateType).IsEqualTo(TransportRateType.Minimum);
    }

    [Test]
    public async Task CalculateTotalTransportCost_MultipleFullLoads_CalculatesCorrectly()
    {
        // Total volume: 100 * 20 = 2000 m³
        // Full load capacity: 800 m³ → ceil(2000/800) = 3 loads
        // Full load cost: 3 * 10_000 = 30_000
        // Per m³: 500 * 2000 = 1_000_000
        var route = CreateRoute(perM3Rate: 500, minimumRate: 0, fullLoadRate: 10_000, fullLoadCapacityM3: 800);
        var (cost, rateType) = HaulingRateService.CalculateTotalTransportCost(route, 100.0, 20);
        await Assert.That(cost).IsEqualTo(30_000);
        await Assert.That(rateType).IsEqualTo(TransportRateType.FullLoad);
    }

    [Test]
    public async Task CalculateTotalTransportCost_ZeroVolume_ReturnsZeroOrMinimum()
    {
        var route = CreateRoute(perM3Rate: 500, minimumRate: 10_000);
        var (cost, rateType) = HaulingRateService.CalculateTotalTransportCost(route, 0, 10);
        // 0 m³ * 500 = 0 < 10000 minimum
        await Assert.That(cost).IsEqualTo(10_000);
        await Assert.That(rateType).IsEqualTo(TransportRateType.Minimum);
    }

    [Test]
    public async Task CalculateTotalTransportCost_ZeroUnits_ReturnsZeroOrMinimum()
    {
        var route = CreateRoute(perM3Rate: 500, minimumRate: 10_000);
        var (cost, rateType) = HaulingRateService.CalculateTotalTransportCost(route, 10.0, 0);
        // 10 * 0 = 0 m³ → 500 * 0 = 0 < 10000
        await Assert.That(cost).IsEqualTo(10_000);
        await Assert.That(rateType).IsEqualTo(TransportRateType.Minimum);
    }

    // --- DisplayName ---

    [Test]
    public async Task DisplayName_FormatsCorrectly()
    {
        var route = CreateRoute();
        await Assert.That(route.DisplayName).IsEqualTo("Jita \u2192 Amarr");
    }
}
