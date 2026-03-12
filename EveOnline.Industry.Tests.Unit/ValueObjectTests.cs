using EveOnline.Industry.Domain.ValueObjects;

namespace EveOnline.Industry.Tests.Unit;

public class IskTests
{
    [Test]
    public async Task Isk_Addition_ReturnsCorrectSum()
    {
        var a = new Isk(100_000);
        var b = new Isk(50_000);
        await Assert.That((a + b).Value).IsEqualTo(150_000);
    }

    [Test]
    public async Task Isk_Subtraction_ReturnsCorrectDifference()
    {
        var a = new Isk(100_000);
        var b = new Isk(30_000);
        await Assert.That((a - b).Value).IsEqualTo(70_000);
    }

    [Test]
    public async Task Isk_Multiplication_ReturnsCorrectProduct()
    {
        var a = new Isk(100_000);
        await Assert.That((a * 3.0).Value).IsEqualTo(300_000);
    }

    [Test]
    public async Task Isk_Division_ReturnsCorrectQuotient()
    {
        var a = new Isk(100_000);
        await Assert.That((a / 4.0).Value).IsEqualTo(25_000);
    }

    [Test]
    public async Task Isk_Comparison_WorksCorrectly()
    {
        var high = new Isk(100_000);
        var low = new Isk(50_000);
        await Assert.That(high > low).IsTrue();
        await Assert.That(low < high).IsTrue();
        await Assert.That(high >= high).IsTrue();
        await Assert.That(low <= high).IsTrue();
    }

    [Test]
    public async Task Isk_ToString_FormatsWithTwoDecimals()
    {
        var isk = new Isk(1234567.89);
        await Assert.That(isk.ToString()).IsEqualTo("1,234,567.89");
    }

    [Test]
    public async Task Isk_Zero_HasZeroValue()
    {
        await Assert.That(Isk.Zero.Value).IsEqualTo(0);
    }
}

public class PercentageTests
{
    [Test]
    public async Task Percentage_AsDecimal_DividesByHundred()
    {
        var pct = new Percentage(3.5);
        await Assert.That(pct.AsDecimal()).IsEqualTo(0.035);
    }

    [Test]
    public async Task Percentage_AsDecimal_Zero_ReturnsZero()
    {
        await Assert.That(Percentage.Zero.AsDecimal()).IsEqualTo(0);
    }

    [Test]
    public async Task Percentage_AsDecimal_Hundred_ReturnsOne()
    {
        var pct = new Percentage(100);
        await Assert.That(pct.AsDecimal()).IsEqualTo(1.0);
    }

    [Test]
    public async Task Percentage_Comparison_WorksCorrectly()
    {
        var high = new Percentage(10.0);
        var low = new Percentage(3.5);
        await Assert.That(high > low).IsTrue();
        await Assert.That(low < high).IsTrue();
    }

    [Test]
    public async Task Percentage_ToString_FormatsCorrectly()
    {
        var pct = new Percentage(3.5);
        await Assert.That(pct.ToString()).IsEqualTo("3.5%");
    }
}

public class VolumeTests
{
    [Test]
    public async Task Volume_Addition_ReturnsCorrectSum()
    {
        var a = new Volume(100.5);
        var b = new Volume(200.3);
        await Assert.That((a + b).Value).IsEqualTo(300.8);
    }

    [Test]
    public async Task Volume_Subtraction_ReturnsCorrectDifference()
    {
        var a = new Volume(500.0);
        var b = new Volume(200.0);
        await Assert.That((a - b).Value).IsEqualTo(300.0);
    }

    [Test]
    public async Task Volume_Multiplication_ReturnsCorrectProduct()
    {
        var v = new Volume(10.0);
        await Assert.That((v * 5.0).Value).IsEqualTo(50.0);
    }

    [Test]
    public async Task Volume_Comparison_WorksCorrectly()
    {
        var large = new Volume(60_000);
        var small = new Volume(10);
        await Assert.That(large > small).IsTrue();
        await Assert.That(small < large).IsTrue();
    }

    [Test]
    public async Task Volume_ToString_FormatsCorrectly()
    {
        var v = new Volume(1234.5);
        await Assert.That(v.ToString()).IsEqualTo("1,234.5 m³");
    }

    [Test]
    public async Task Volume_Zero_HasZeroValue()
    {
        await Assert.That(Volume.Zero.Value).IsEqualTo(0);
    }
}
