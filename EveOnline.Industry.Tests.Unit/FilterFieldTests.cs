using EveOnline.Industry.ViewModels;

namespace EveOnline.Industry.Tests.Unit;

public class FilterFieldTests
{
    // --- AsDouble ---

    [Test]
    public async Task AsDouble_ValidNumber_ReturnsValue()
    {
        var field = new FilterField("Min") { Text = "1000.50" };
        await Assert.That(field.AsDouble()).IsEqualTo(1000.50);
    }

    [Test]
    public async Task AsDouble_WithCommas_ParsesCorrectly()
    {
        var field = new FilterField("Min") { Text = "1,000,000.50" };
        await Assert.That(field.AsDouble()).IsEqualTo(1_000_000.50);
    }

    [Test]
    public async Task AsDouble_NullText_ReturnsNull()
    {
        var field = new FilterField("Min") { Text = null };
        await Assert.That(field.AsDouble()).IsNull();
    }

    [Test]
    public async Task AsDouble_EmptyText_ReturnsNull()
    {
        var field = new FilterField("Min") { Text = "" };
        await Assert.That(field.AsDouble()).IsNull();
    }

    [Test]
    public async Task AsDouble_NonNumeric_ReturnsNull()
    {
        var field = new FilterField("Min") { Text = "abc" };
        await Assert.That(field.AsDouble()).IsNull();
    }

    [Test]
    public async Task AsDouble_WholeNumber_ReturnsAsDouble()
    {
        var field = new FilterField("Min") { Text = "500" };
        await Assert.That(field.AsDouble()).IsEqualTo(500.0);
    }

    // --- AsLong ---

    [Test]
    public async Task AsLong_ValidNumber_ReturnsValue()
    {
        var field = new FilterField("Min") { Text = "123456789" };
        await Assert.That(field.AsLong()).IsEqualTo(123456789L);
    }

    [Test]
    public async Task AsLong_WithCommas_ParsesCorrectly()
    {
        var field = new FilterField("Min") { Text = "1,000,000" };
        await Assert.That(field.AsLong()).IsEqualTo(1_000_000L);
    }

    [Test]
    public async Task AsLong_NullText_ReturnsNull()
    {
        var field = new FilterField("Min") { Text = null };
        await Assert.That(field.AsLong()).IsNull();
    }

    [Test]
    public async Task AsLong_EmptyText_ReturnsNull()
    {
        var field = new FilterField("Min") { Text = "" };
        await Assert.That(field.AsLong()).IsNull();
    }

    [Test]
    public async Task AsLong_NonNumeric_ReturnsNull()
    {
        var field = new FilterField("Min") { Text = "xyz" };
        await Assert.That(field.AsLong()).IsNull();
    }

    // --- AsInt ---

    [Test]
    public async Task AsInt_ValidNumber_ReturnsValue()
    {
        var field = new FilterField("Min") { Text = "42" };
        await Assert.That(field.AsInt()).IsEqualTo(42);
    }

    [Test]
    public async Task AsInt_WithCommas_ParsesCorrectly()
    {
        var field = new FilterField("Min") { Text = "1,000" };
        await Assert.That(field.AsInt()).IsEqualTo(1000);
    }

    [Test]
    public async Task AsInt_NullText_ReturnsNull()
    {
        var field = new FilterField("Min") { Text = null };
        await Assert.That(field.AsInt()).IsNull();
    }

    [Test]
    public async Task AsInt_EmptyText_ReturnsNull()
    {
        var field = new FilterField("Min") { Text = "" };
        await Assert.That(field.AsInt()).IsNull();
    }

    [Test]
    public async Task AsInt_NonNumeric_ReturnsNull()
    {
        var field = new FilterField("Min") { Text = "hello" };
        await Assert.That(field.AsInt()).IsNull();
    }

    // --- Clear ---

    [Test]
    public async Task Clear_ResetsToDefaultValue()
    {
        var field = new FilterField("Min", defaultValue: "100") { Text = "999" };
        field.Clear();
        await Assert.That(field.Text).IsEqualTo("100");
    }

    [Test]
    public async Task Clear_NoDefault_SetsToNull()
    {
        var field = new FilterField("Min") { Text = "999" };
        field.Clear();
        await Assert.That(field.Text).IsNull();
    }

    // --- Constructor ---

    [Test]
    public async Task Constructor_SetsProperties()
    {
        var field = new FilterField("Price", "e.g. 1000", 150, "500");
        await Assert.That(field.Label).IsEqualTo("Price");
        await Assert.That(field.Watermark).IsEqualTo("e.g. 1000");
        await Assert.That(field.Width).IsEqualTo(150);
        await Assert.That(field.DefaultValue).IsEqualTo("500");
        await Assert.That(field.Text).IsEqualTo("500"); // Text initialized to default
    }

    [Test]
    public async Task Constructor_DefaultsWidthTo120()
    {
        var field = new FilterField("Min");
        await Assert.That(field.Width).IsEqualTo(120);
    }
}
