using EveOnline.Industry.Infrastructure.Local.Persistance;
using EveOnline.Industry.ViewModels;

namespace EveOnline.Industry.Tests.Unit;

public class RoundedMarketComparerTests
{
    private static MarketComparisonRow CreateRow(
        double? margin = null,
        double? marginPercent = null,
        double? sourceMinSell = null,
        double? destMinSell = null,
        long sourceSellVolume = 0,
        long destSellVolume = 0)
    {
        var dto = new MarketComparisonDto
        {
            TypeId = 34,
            TypeName = "Tritanium",
            CategoryPath = "Minerals",
            Margin = margin,
            MarginPercent = marginPercent,
            SourceMinSell = sourceMinSell,
            DestMinSell = destMinSell,
            SourceSellVolume = sourceSellVolume,
            DestSellVolume = destSellVolume
        };
        return new MarketComparisonRow(dto);
    }

    // --- Primary sort (no rounding) ---

    [Test]
    public async Task Compare_PrimaryAscending_SortsCorrectly()
    {
        var comparer = new RoundedMarketComparer("Margin", false, null, null, false);
        var row1 = CreateRow(margin: 100);
        var row2 = CreateRow(margin: 200);

        var result = comparer.Compare(row1, row2);
        await Assert.That(result).IsLessThan(0);
    }

    [Test]
    public async Task Compare_PrimaryDescending_SortsCorrectly()
    {
        var comparer = new RoundedMarketComparer("Margin", true, null, null, false);
        var row1 = CreateRow(margin: 100);
        var row2 = CreateRow(margin: 200);

        var result = comparer.Compare(row1, row2);
        await Assert.That(result).IsGreaterThan(0);
    }

    // --- Bucketed rounding ---

    [Test]
    public async Task Compare_WithRounding_GroupsValuesByBucket()
    {
        // Rounding = 1000: values 1100 and 1800 both floor to 1000, so primary is equal
        var comparer = new RoundedMarketComparer("Margin", false, 1000, null, false);
        var row1 = CreateRow(margin: 1100);
        var row2 = CreateRow(margin: 1800);

        var result = comparer.Compare(row1, row2);
        await Assert.That(result).IsEqualTo(0);
    }

    [Test]
    public async Task Compare_WithRounding_DifferentBuckets_SortsCorrectly()
    {
        // Rounding = 1000: 999 → 0, 1001 → 1000
        var comparer = new RoundedMarketComparer("Margin", false, 1000, null, false);
        var row1 = CreateRow(margin: 999);
        var row2 = CreateRow(margin: 1001);

        var result = comparer.Compare(row1, row2);
        await Assert.That(result).IsLessThan(0);
    }

    // --- Secondary sort ---

    [Test]
    public async Task Compare_PrimaryEqual_UsesSecondarySort()
    {
        // Same margin, different destMinSell
        var comparer = new RoundedMarketComparer("Margin", false, null, "DestMinSell", false);
        var row1 = CreateRow(margin: 100, destMinSell: 500);
        var row2 = CreateRow(margin: 100, destMinSell: 300);

        var result = comparer.Compare(row1, row2);
        await Assert.That(result).IsGreaterThan(0); // 500 > 300
    }

    [Test]
    public async Task Compare_PrimaryEqualByRounding_UsesSecondarySort()
    {
        // Rounding groups primary together, then secondary decides
        var comparer = new RoundedMarketComparer("Margin", false, 1000, "DestMinSell", true);
        var row1 = CreateRow(margin: 1100, destMinSell: 500);
        var row2 = CreateRow(margin: 1800, destMinSell: 300);

        // Primary both floor to 1000, secondary descending: 500 vs 300, -cmp of (500 > 300) = -1 → row1 comes first
        var result = comparer.Compare(row1, row2);
        await Assert.That(result).IsLessThan(0); // row1 first (secondary desc: higher value first → negative)
    }

    // --- Null handling ---

    [Test]
    public async Task Compare_NullRowsFirst_BothNull_ReturnsZero()
    {
        var comparer = new RoundedMarketComparer("Margin", false, null, null, false);
        await Assert.That(comparer.Compare(null, null)).IsEqualTo(0);
    }

    [Test]
    public async Task Compare_NullX_ReturnsPositive()
    {
        var comparer = new RoundedMarketComparer("Margin", false, null, null, false);
        var row = CreateRow(margin: 100);
        await Assert.That(comparer.Compare(null, row)).IsGreaterThan(0);
    }

    [Test]
    public async Task Compare_NullY_ReturnsNegative()
    {
        var comparer = new RoundedMarketComparer("Margin", false, null, null, false);
        var row = CreateRow(margin: 100);
        await Assert.That(comparer.Compare(row, null)).IsLessThan(0);
    }

    [Test]
    public async Task Compare_NullPropertyValue_SortsLast()
    {
        var comparer = new RoundedMarketComparer("Margin", false, null, null, false);
        var rowWithValue = CreateRow(margin: 100);
        var rowWithNull = CreateRow(margin: null);

        // null sorts last (returns 1 when x is null)
        await Assert.That(comparer.Compare(rowWithNull, rowWithValue)).IsGreaterThan(0);
        await Assert.That(comparer.Compare(rowWithValue, rowWithNull)).IsLessThan(0);
    }

    // --- No primary property ---

    [Test]
    public async Task Compare_NoPrimaryProperty_ReturnsZero()
    {
        var comparer = new RoundedMarketComparer(null, false, null, null, false);
        var row1 = CreateRow(margin: 100);
        var row2 = CreateRow(margin: 200);

        await Assert.That(comparer.Compare(row1, row2)).IsEqualTo(0);
    }

    // --- GetRoundedPrimaryValue ---

    [Test]
    public async Task GetRoundedPrimaryValue_WithRounding_ReturnsFlooredValue()
    {
        var comparer = new RoundedMarketComparer("Margin", false, 1000, null, false);
        var row = CreateRow(margin: 1500);

        var result = comparer.GetRoundedPrimaryValue(row);
        await Assert.That(result).IsEqualTo(1000);
    }

    [Test]
    public async Task GetRoundedPrimaryValue_WithoutRounding_ReturnsExactValue()
    {
        var comparer = new RoundedMarketComparer("Margin", false, null, null, false);
        var row = CreateRow(margin: 1500);

        var result = comparer.GetRoundedPrimaryValue(row);
        await Assert.That(result).IsEqualTo(1500);
    }

    [Test]
    public async Task GetRoundedPrimaryValue_NoPrimaryProperty_ReturnsNull()
    {
        var comparer = new RoundedMarketComparer(null, false, null, null, false);
        var row = CreateRow(margin: 1500);

        var result = comparer.GetRoundedPrimaryValue(row);
        await Assert.That(result).IsNull();
    }
}
