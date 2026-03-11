using System.Globalization;
using EveOnline.Industry.Helpers;

namespace EveOnline.Industry.Tests.Unit;

public class IskConverterTests
{
    private readonly IskConverter _converter = new();

    // --- ISK format ---

    [Test]
    public async Task Convert_IskFormat_FormatsWithTwoDecimals()
    {
        var result = _converter.Convert(1234567.89, typeof(string), "isk", CultureInfo.InvariantCulture);
        await Assert.That(result).IsEqualTo("1,234,567.89");
    }

    [Test]
    public async Task Convert_IskFormat_WholeNumber_ShowsTwoDecimals()
    {
        var result = _converter.Convert(1234567.0, typeof(string), "isk", CultureInfo.InvariantCulture);
        await Assert.That(result).IsEqualTo("1,234,567.00");
    }

    [Test]
    public async Task Convert_IskFormat_SmallNumber()
    {
        var result = _converter.Convert(5.5, typeof(string), "isk", CultureInfo.InvariantCulture);
        await Assert.That(result).IsEqualTo("5.50");
    }

    // --- Volume format ---

    [Test]
    public async Task Convert_VolFormat_FormatsWithNoDecimals()
    {
        var result = _converter.Convert(1234567.0, typeof(string), "vol", CultureInfo.InvariantCulture);
        await Assert.That(result).IsEqualTo("1,234,567");
    }

    // --- Percentage format ---

    [Test]
    public async Task Convert_PctFormat_FormatsTwoDecimals()
    {
        var result = _converter.Convert(15.678, typeof(string), "pct", CultureInfo.InvariantCulture);
        await Assert.That(result).IsEqualTo("15.68");
    }

    // --- M3 format ---

    [Test]
    public async Task Convert_M3Format_FormatsWithUpToTwoDecimals()
    {
        var result = _converter.Convert(1234.56, typeof(string), "m3", CultureInfo.InvariantCulture);
        await Assert.That(result).IsEqualTo("1,234.56");
    }

    [Test]
    public async Task Convert_M3Format_WholeNumber_NoDecimals()
    {
        var result = _converter.Convert(1234.0, typeof(string), "m3", CultureInfo.InvariantCulture);
        await Assert.That(result).IsEqualTo("1,234");
    }

    // --- Default format ---

    [Test]
    public async Task Convert_DefaultFormat_UsesIskFormat()
    {
        var result = _converter.Convert(1234.56, typeof(string), null, CultureInfo.InvariantCulture);
        await Assert.That(result).IsEqualTo("1,234.56");
    }

    // --- Null input ---

    [Test]
    public async Task Convert_NullValue_ReturnsNull()
    {
        var result = _converter.Convert(null, typeof(string), "isk", CultureInfo.InvariantCulture);
        await Assert.That(result).IsNull();
    }

    // --- Different numeric types ---

    [Test]
    public async Task Convert_DecimalInput_Converts()
    {
        var result = _converter.Convert(1234.56m, typeof(string), "isk", CultureInfo.InvariantCulture);
        await Assert.That(result).IsEqualTo("1,234.56");
    }

    [Test]
    public async Task Convert_FloatInput_Converts()
    {
        var result = _converter.Convert(1234.5f, typeof(string), "isk", CultureInfo.InvariantCulture);
        await Assert.That(result).IsEqualTo("1,234.50");
    }

    [Test]
    public async Task Convert_LongInput_Converts()
    {
        var result = _converter.Convert(1234567L, typeof(string), "isk", CultureInfo.InvariantCulture);
        await Assert.That(result).IsEqualTo("1,234,567.00");
    }

    [Test]
    public async Task Convert_IntInput_Converts()
    {
        var result = _converter.Convert(1234567, typeof(string), "isk", CultureInfo.InvariantCulture);
        await Assert.That(result).IsEqualTo("1,234,567.00");
    }

    // --- Non-numeric input ---

    [Test]
    public async Task Convert_StringInput_ReturnsToString()
    {
        var result = _converter.Convert("not a number", typeof(string), "isk", CultureInfo.InvariantCulture);
        await Assert.That(result).IsEqualTo("not a number");
    }

    // --- Negative numbers ---

    [Test]
    [NotInParallel(nameof(IskConverter))]
    public async Task Convert_NegativeNumber_DefaultFormat_ShowsMinus()
    {
        IskConverter.UseAccountingNegatives = false;
        var result = new IskConverter().Convert(-1234.56, typeof(string), "isk", CultureInfo.InvariantCulture);
        await Assert.That(result).IsEqualTo("-1,234.56");
    }

    [Test]
    [NotInParallel(nameof(IskConverter))]
    public async Task Convert_NegativeNumber_AccountingFormat_ShowsParens()
    {
        IskConverter.UseAccountingNegatives = true;
        var result = new IskConverter().Convert(-1234.56, typeof(string), "isk", CultureInfo.InvariantCulture);
        await Assert.That(result).IsEqualTo("(1,234.56)");
        IskConverter.UseAccountingNegatives = false;
    }

    [Test]
    public async Task Convert_Zero_ShowsZero()
    {
        var result = _converter.Convert(0.0, typeof(string), "isk", CultureInfo.InvariantCulture);
        await Assert.That(result).IsEqualTo("0.00");
    }
}
