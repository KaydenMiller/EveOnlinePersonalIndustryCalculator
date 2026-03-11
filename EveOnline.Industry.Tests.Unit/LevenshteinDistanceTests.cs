using EveOnline.Industry.Helpers;

namespace EveOnline.Industry.Tests.Unit;

public class LevenshteinDistanceTests
{
    // --- Compute ---

    [Test]
    public async Task Compute_IdenticalStrings_ReturnsZero()
    {
        await Assert.That(LevenshteinDistance.Compute("kitten", "kitten")).IsEqualTo(0);
    }

    [Test]
    public async Task Compute_CaseInsensitive_ReturnsZero()
    {
        await Assert.That(LevenshteinDistance.Compute("Drake", "drake")).IsEqualTo(0);
    }

    [Test]
    public async Task Compute_SingleInsertion_ReturnsOne()
    {
        // "cat" → "cats" (insert s)
        await Assert.That(LevenshteinDistance.Compute("cat", "cats")).IsEqualTo(1);
    }

    [Test]
    public async Task Compute_SingleDeletion_ReturnsOne()
    {
        // "cats" → "cat" (delete s)
        await Assert.That(LevenshteinDistance.Compute("cats", "cat")).IsEqualTo(1);
    }

    [Test]
    public async Task Compute_SingleSubstitution_ReturnsOne()
    {
        // "cat" → "car" (substitute t→r)
        await Assert.That(LevenshteinDistance.Compute("cat", "car")).IsEqualTo(1);
    }

    [Test]
    public async Task Compute_KnownDistance_KittenSitting()
    {
        // "kitten" → "sitting" = 3 (case-insensitive)
        await Assert.That(LevenshteinDistance.Compute("kitten", "sitting")).IsEqualTo(3);
    }

    [Test]
    public async Task Compute_KnownDistance_SaturdaySunday()
    {
        // "Saturday" → "Sunday" = 3
        await Assert.That(LevenshteinDistance.Compute("Saturday", "Sunday")).IsEqualTo(3);
    }

    [Test]
    public async Task Compute_EmptySource_ReturnsTargetLength()
    {
        await Assert.That(LevenshteinDistance.Compute("", "abc")).IsEqualTo(3);
    }

    [Test]
    public async Task Compute_EmptyTarget_ReturnsSourceLength()
    {
        await Assert.That(LevenshteinDistance.Compute("abc", "")).IsEqualTo(3);
    }

    [Test]
    public async Task Compute_BothEmpty_ReturnsZero()
    {
        await Assert.That(LevenshteinDistance.Compute("", "")).IsEqualTo(0);
    }

    [Test]
    public async Task Compute_CommonPrefix_StrippedCorrectly()
    {
        // "prefix_abc" vs "prefix_xyz" — common prefix "prefix_" stripped
        // Remaining: "abc" vs "xyz" → distance 3
        await Assert.That(LevenshteinDistance.Compute("prefix_abc", "prefix_xyz")).IsEqualTo(3);
    }

    [Test]
    public async Task Compute_CommonSuffix_StrippedCorrectly()
    {
        // "abc_suffix" vs "xyz_suffix" — common suffix "_suffix" stripped
        // Remaining: "abc" vs "xyz" → distance 3
        await Assert.That(LevenshteinDistance.Compute("abc_suffix", "xyz_suffix")).IsEqualTo(3);
    }

    [Test]
    public async Task Compute_CommonPrefixAndSuffix_StrippedCorrectly()
    {
        // "hello_abc_world" vs "hello_xyz_world"
        // Common prefix "hello_", common suffix "_world"
        // Remaining: "abc" vs "xyz" → distance 3
        await Assert.That(LevenshteinDistance.Compute("hello_abc_world", "hello_xyz_world")).IsEqualTo(3);
    }

    [Test]
    public async Task Compute_DrakeDrke_ReturnsOne()
    {
        // Typo scenario: "Drake" vs "Drke" — missing 'a' → distance 1
        await Assert.That(LevenshteinDistance.Compute("Drake", "Drke")).IsEqualTo(1);
    }

    [Test]
    public async Task Compute_TritaniumTritanum_ReturnsOne()
    {
        // "Tritanium" vs "Tritanum" — delete 'i' → distance 1
        await Assert.That(LevenshteinDistance.Compute("Tritanium", "Tritanum")).IsEqualTo(1);
    }

    // --- IsWithinDistance ---

    [Test]
    public async Task IsWithinDistance_WithinThreshold_ReturnsTrue()
    {
        await Assert.That(LevenshteinDistance.IsWithinDistance("cat", "car", 1)).IsTrue();
    }

    [Test]
    public async Task IsWithinDistance_ExactlyAtThreshold_ReturnsTrue()
    {
        await Assert.That(LevenshteinDistance.IsWithinDistance("kitten", "sitting", 3)).IsTrue();
    }

    [Test]
    public async Task IsWithinDistance_ExceedsThreshold_ReturnsFalse()
    {
        await Assert.That(LevenshteinDistance.IsWithinDistance("kitten", "sitting", 2)).IsFalse();
    }

    [Test]
    public async Task IsWithinDistance_LengthDifferenceExceedsMax_ReturnsFalseWithoutComputing()
    {
        // "ab" (length 2) vs "abcdef" (length 6) — difference 4 > maxDistance 2
        await Assert.That(LevenshteinDistance.IsWithinDistance("ab", "abcdef", 2)).IsFalse();
    }

    [Test]
    public async Task IsWithinDistance_ZeroDistance_IdenticalStrings()
    {
        await Assert.That(LevenshteinDistance.IsWithinDistance("test", "test", 0)).IsTrue();
    }

    [Test]
    public async Task IsWithinDistance_ZeroDistance_DifferentStrings_ReturnsFalse()
    {
        await Assert.That(LevenshteinDistance.IsWithinDistance("test", "tess", 0)).IsFalse();
    }

    [Test]
    public async Task IsWithinDistance_EmptyStrings_ReturnsTrue()
    {
        await Assert.That(LevenshteinDistance.IsWithinDistance("", "", 0)).IsTrue();
    }
}
