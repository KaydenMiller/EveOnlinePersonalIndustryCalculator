using EveOnline.Industry.Domain.Services;

namespace EveOnline.Industry.Tests.Unit;

public class TradingCalculationsTests
{
    // --- CalculateBuyCost ---

    [Test]
    public async Task CalculateBuyCost_ReturnsProductOfPriceAndUnits()
    {
        var result = TradingCalculationService.CalculateBuyCost(100.50, 10);
        await Assert.That(result).IsEqualTo(1_005.0);
    }

    [Test]
    public async Task CalculateBuyCost_ZeroUnits_ReturnsZero()
    {
        var result = TradingCalculationService.CalculateBuyCost(100.0, 0);
        await Assert.That(result).IsEqualTo(0);
    }

    [Test]
    public async Task CalculateBuyCost_ZeroPrice_ReturnsZero()
    {
        var result = TradingCalculationService.CalculateBuyCost(0, 100);
        await Assert.That(result).IsEqualTo(0);
    }

    // --- CalculateGrossRevenue ---

    [Test]
    public async Task CalculateGrossRevenue_ReturnsProductOfPriceAndUnits()
    {
        var result = TradingCalculationService.CalculateGrossRevenue(200.0, 5);
        await Assert.That(result).IsEqualTo(1_000.0);
    }

    // --- CalculateBrokerFee ---

    [Test]
    public async Task CalculateBrokerFee_CalculatesCorrectly()
    {
        // 1,000,000 * 3.0 / 100 = 30,000
        var result = TradingCalculationService.CalculateBrokerFee(1_000_000, 3.0);
        await Assert.That(result).IsEqualTo(30_000);
    }

    [Test]
    public async Task CalculateBrokerFee_ZeroPercent_ReturnsZero()
    {
        var result = TradingCalculationService.CalculateBrokerFee(1_000_000, 0);
        await Assert.That(result).IsEqualTo(0);
    }

    [Test]
    public async Task CalculateBrokerFee_ZeroCost_ReturnsZero()
    {
        var result = TradingCalculationService.CalculateBrokerFee(0, 5.0);
        await Assert.That(result).IsEqualTo(0);
    }

    // --- CalculateSalesTax ---

    [Test]
    public async Task CalculateSalesTax_CalculatesCorrectly()
    {
        // 500,000 * 3.6 / 100 = 18,000
        var result = TradingCalculationService.CalculateSalesTax(500_000, 3.6);
        await Assert.That(result).IsEqualTo(18_000);
    }

    [Test]
    public async Task CalculateSalesTax_ZeroPercent_ReturnsZero()
    {
        var result = TradingCalculationService.CalculateSalesTax(500_000, 0);
        await Assert.That(result).IsEqualTo(0);
    }

    // --- CalculateNetProfit ---

    [Test]
    public async Task CalculateNetProfit_Positive_ReturnsCorrectProfit()
    {
        var result = TradingCalculationService.CalculateNetProfit(100_000, 80_000);
        await Assert.That(result).IsEqualTo(20_000);
    }

    [Test]
    public async Task CalculateNetProfit_Negative_ReturnsNegative()
    {
        var result = TradingCalculationService.CalculateNetProfit(80_000, 100_000);
        await Assert.That(result).IsEqualTo(-20_000);
    }

    [Test]
    public async Task CalculateNetProfit_BreakEven_ReturnsZero()
    {
        var result = TradingCalculationService.CalculateNetProfit(50_000, 50_000);
        await Assert.That(result).IsEqualTo(0);
    }

    // --- CalculateIskPerM3 ---

    [Test]
    public async Task CalculateIskPerM3_ReturnsCorrectRatio()
    {
        var result = TradingCalculationService.CalculateIskPerM3(100_000, 500);
        await Assert.That(result).IsEqualTo(200);
    }

    [Test]
    public async Task CalculateIskPerM3_ZeroVolume_ReturnsZero()
    {
        var result = TradingCalculationService.CalculateIskPerM3(100_000, 0);
        await Assert.That(result).IsEqualTo(0);
    }

    [Test]
    public async Task CalculateIskPerM3_NegativeProfit_ReturnsNegative()
    {
        var result = TradingCalculationService.CalculateIskPerM3(-50_000, 250);
        await Assert.That(result).IsEqualTo(-200);
    }

    // --- CalculateMaxUnitsPerLoad ---

    [Test]
    public async Task CalculateMaxUnitsPerLoad_ExactFit_ReturnsExactCount()
    {
        var result = TradingCalculationService.CalculateMaxUnitsPerLoad(60_000, 1_000);
        await Assert.That(result).IsEqualTo(60);
    }

    [Test]
    public async Task CalculateMaxUnitsPerLoad_PartialFit_FloorsDown()
    {
        var result = TradingCalculationService.CalculateMaxUnitsPerLoad(60_000, 7_000);
        // 60000 / 7000 = 8.57 → floor = 8
        await Assert.That(result).IsEqualTo(8);
    }

    [Test]
    public async Task CalculateMaxUnitsPerLoad_ZeroVolume_ReturnsZero()
    {
        var result = TradingCalculationService.CalculateMaxUnitsPerLoad(60_000, 0);
        await Assert.That(result).IsEqualTo(0);
    }

    [Test]
    public async Task CalculateMaxUnitsPerLoad_LargeItem_ReturnsSingleUnit()
    {
        var result = TradingCalculationService.CalculateMaxUnitsPerLoad(60_000, 50_000);
        await Assert.That(result).IsEqualTo(1);
    }

    [Test]
    public async Task CalculateMaxUnitsPerLoad_ItemLargerThanCapacity_ReturnsZero()
    {
        var result = TradingCalculationService.CalculateMaxUnitsPerLoad(60_000, 70_000);
        await Assert.That(result).IsEqualTo(0);
    }

    // --- CalculateSpread ---

    [Test]
    public async Task CalculateSpread_ValidPrices_ReturnsCorrectPercentage()
    {
        // (100 - 80) / 100 * 100 = 20%
        var result = TradingCalculationService.CalculateSpread(100.0, 80.0);
        await Assert.That(result).IsEqualTo(20.0);
    }

    [Test]
    public async Task CalculateSpread_NegativeSpread_ReturnsNegative()
    {
        // Buy higher than sell: (100 - 120) / 100 * 100 = -20%
        var result = TradingCalculationService.CalculateSpread(100.0, 120.0);
        await Assert.That(result).IsEqualTo(-20.0);
    }

    [Test]
    public async Task CalculateSpread_SamePrices_ReturnsZero()
    {
        var result = TradingCalculationService.CalculateSpread(100.0, 100.0);
        await Assert.That(result).IsEqualTo(0);
    }

    [Test]
    public async Task CalculateSpread_NullBestSell_ReturnsNull()
    {
        var result = TradingCalculationService.CalculateSpread(null, 80.0);
        await Assert.That(result).IsNull();
    }

    [Test]
    public async Task CalculateSpread_ZeroBestSell_ReturnsNull()
    {
        var result = TradingCalculationService.CalculateSpread(0, 80.0);
        await Assert.That(result).IsNull();
    }

    [Test]
    public async Task CalculateSpread_NullBestBuy_ReturnsNull()
    {
        var result = TradingCalculationService.CalculateSpread(100.0, null);
        await Assert.That(result).IsNull();
    }

    [Test]
    public async Task CalculateSpread_BothNull_ReturnsNull()
    {
        var result = TradingCalculationService.CalculateSpread(null, null);
        await Assert.That(result).IsNull();
    }

    // --- CalculateMds ---

    [Test]
    public async Task CalculateMds_ValidInputs_ReturnsCorrectRatio()
    {
        var result = TradingCalculationService.CalculateMds(3000, 100);
        await Assert.That(result).IsEqualTo(30.0);
    }

    [Test]
    public async Task CalculateMds_ZeroConsumption_ReturnsNull()
    {
        var result = TradingCalculationService.CalculateMds(3000, 0);
        await Assert.That(result).IsNull();
    }

    [Test]
    public async Task CalculateMds_NegativeConsumption_ReturnsNull()
    {
        var result = TradingCalculationService.CalculateMds(3000, -1);
        await Assert.That(result).IsNull();
    }

    [Test]
    public async Task CalculateMds_ZeroVolume_ReturnsZero()
    {
        var result = TradingCalculationService.CalculateMds(0, 100);
        await Assert.That(result).IsEqualTo(0);
    }

    // --- CalculateNetMargin ---

    [Test]
    public async Task CalculateNetMargin_ValidInputs_ReturnsMarginMinusTransport()
    {
        var result = TradingCalculationService.CalculateNetMargin(50_000, 5_000);
        await Assert.That(result).IsEqualTo(45_000);
    }

    [Test]
    public async Task CalculateNetMargin_NullMargin_ReturnsNull()
    {
        var result = TradingCalculationService.CalculateNetMargin(null, 5_000);
        await Assert.That(result).IsNull();
    }

    [Test]
    public async Task CalculateNetMargin_TransportExceedsMargin_ReturnsNegative()
    {
        var result = TradingCalculationService.CalculateNetMargin(5_000, 10_000);
        await Assert.That(result).IsEqualTo(-5_000);
    }

    // --- CalculateNetMarginPercent ---

    [Test]
    public async Task CalculateNetMarginPercent_ValidInputs_ReturnsCorrectPercentage()
    {
        // 10_000 / 100_000 * 100 = 10%
        var result = TradingCalculationService.CalculateNetMarginPercent(10_000, 100_000);
        await Assert.That(result).IsEqualTo(10.0);
    }

    [Test]
    public async Task CalculateNetMarginPercent_NullNetMargin_ReturnsNull()
    {
        var result = TradingCalculationService.CalculateNetMarginPercent(null, 100_000);
        await Assert.That(result).IsNull();
    }

    [Test]
    public async Task CalculateNetMarginPercent_NullSourcePrice_ReturnsNull()
    {
        var result = TradingCalculationService.CalculateNetMarginPercent(10_000, null);
        await Assert.That(result).IsNull();
    }

    [Test]
    public async Task CalculateNetMarginPercent_ZeroSourcePrice_ReturnsNull()
    {
        var result = TradingCalculationService.CalculateNetMarginPercent(10_000, 0);
        await Assert.That(result).IsNull();
    }

    // --- Full Profit Scenario (integration-style) ---

    [Test]
    public async Task FullProfitScenario_CalculatesCorrectProfit()
    {
        double sourcePrice = 1_000;
        double destPrice = 1_500;
        int units = 100;
        double brokerPct = 3.0;   // 3%
        double taxPct = 3.6;      // 3.6%

        var buyCost = TradingCalculationService.CalculateBuyCost(sourcePrice, units);
        var grossRevenue = TradingCalculationService.CalculateGrossRevenue(destPrice, units);
        var brokerFee = TradingCalculationService.CalculateBrokerFee(grossRevenue, brokerPct);
        var salesTax = TradingCalculationService.CalculateSalesTax(grossRevenue, taxPct);
        var totalCost = buyCost + 5_000 + brokerFee + salesTax; // 5000 transport
        var netProfit = TradingCalculationService.CalculateNetProfit(grossRevenue, totalCost);

        // buyCost = 100,000
        // grossRevenue = 150,000
        // brokerFee = 150,000 * 0.03 = 4,500
        // salesTax = 150,000 * 0.036 = 5,400
        // totalCost = 100,000 + 5,000 + 4,500 + 5,400 = 114,900
        // netProfit = 150,000 - 114,900 = 35,100

        await Assert.That(buyCost).IsEqualTo(100_000);
        await Assert.That(grossRevenue).IsEqualTo(150_000);
        await Assert.That(brokerFee).IsEqualTo(4_500);
        await Assert.That(salesTax).IsEqualTo(5_400);
        await Assert.That(totalCost).IsEqualTo(114_900);
        await Assert.That(netProfit).IsEqualTo(35_100);
    }
}
