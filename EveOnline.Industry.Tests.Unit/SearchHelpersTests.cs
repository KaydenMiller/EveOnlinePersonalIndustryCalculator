using EveOnline.Industry.Helpers;

namespace EveOnline.Industry.Tests.Unit;

public class SearchHelpersTests
{
    // --- Exact substring match ---

    [Test]
    public async Task FuzzyMatch_ExactMatch_ReturnsTrue()
    {
        await Assert.That(SearchHelpers.FuzzyMatch("Drake", "Drake")).IsTrue();
    }

    [Test]
    public async Task FuzzyMatch_CaseInsensitiveSubstring_ReturnsTrue()
    {
        await Assert.That(SearchHelpers.FuzzyMatch("Drake Navy Issue", "drake")).IsTrue();
    }

    [Test]
    public async Task FuzzyMatch_PrefixMatch_ReturnsTrue()
    {
        await Assert.That(SearchHelpers.FuzzyMatch("Drake Navy Issue", "Drake")).IsTrue();
    }

    [Test]
    public async Task FuzzyMatch_InfixMatch_ReturnsTrue()
    {
        await Assert.That(SearchHelpers.FuzzyMatch("Drake Navy Issue", "Navy")).IsTrue();
    }

    [Test]
    public async Task FuzzyMatch_SuffixMatch_ReturnsTrue()
    {
        await Assert.That(SearchHelpers.FuzzyMatch("Drake Navy Issue", "Issue")).IsTrue();
    }

    // --- Levenshtein fallback ---

    [Test]
    public async Task FuzzyMatch_SingleTypo_ReturnsTrue()
    {
        // "Drke" → "Drake" — distance 1, threshold max(1, 4/4) = 1
        await Assert.That(SearchHelpers.FuzzyMatch("Drake Navy Issue", "Drke")).IsTrue();
    }

    [Test]
    public async Task FuzzyMatch_TwoTypos_WithSufficientLength_ReturnsTrue()
    {
        // "Tritanum" → "Tritanium" — distance 2, pattern length 8, threshold max(1, 8/4) = 2
        await Assert.That(SearchHelpers.FuzzyMatch("Tritanium", "Tritanum")).IsTrue();
    }

    [Test]
    public async Task FuzzyMatch_TypoExceedsThreshold_ReturnsFalse()
    {
        // "Drk" → "Drake" — distance 2, but pattern length 3, threshold max(1, 3/4) = 1
        // None of the words in "Drake Navy Issue" match "Drk" within distance 1
        await Assert.That(SearchHelpers.FuzzyMatch("Drake Navy Issue", "Drk")).IsFalse();
    }

    // --- Short patterns (< 3 chars) ---

    [Test]
    public async Task FuzzyMatch_ShortPattern_SubstringOnly_ReturnsTrue()
    {
        await Assert.That(SearchHelpers.FuzzyMatch("Drake", "Dr")).IsTrue();
    }

    [Test]
    public async Task FuzzyMatch_ShortPattern_NoSubstringMatch_ReturnsFalse()
    {
        // "Dk" is not a substring of "Drake" and pattern < 3 so no Levenshtein
        await Assert.That(SearchHelpers.FuzzyMatch("Drake", "Dk")).IsFalse();
    }

    [Test]
    public async Task FuzzyMatch_SingleChar_SubstringMatch_ReturnsTrue()
    {
        await Assert.That(SearchHelpers.FuzzyMatch("Drake", "D")).IsTrue();
    }

    [Test]
    public async Task FuzzyMatch_SingleChar_NoMatch_ReturnsFalse()
    {
        await Assert.That(SearchHelpers.FuzzyMatch("Drake", "Z")).IsFalse();
    }

    // --- No false positives from scattered subsequence ---

    [Test]
    public async Task FuzzyMatch_ScatteredCharacters_ReturnsFalse()
    {
        // "drake" characters d...r...a...k...e scattered across "Standard Condenser Packs Large"
        // should NOT match — we don't do subsequence matching
        await Assert.That(SearchHelpers.FuzzyMatch("Standard Condenser Packs Large", "drake")).IsFalse();
    }

    // --- No match ---

    [Test]
    public async Task FuzzyMatch_CompletelyDifferent_ReturnsFalse()
    {
        await Assert.That(SearchHelpers.FuzzyMatch("Drake Navy Issue", "Raven")).IsFalse();
    }

    // --- Word separator handling ---

    [Test]
    public async Task FuzzyMatch_TypoMatchesAcrossWordBoundary_ChecksEachWord()
    {
        // Words: "Heavy", "Assault", "Missile", "Launcher", "II"
        // "Missle" → "Missile" — distance 1, threshold max(1, 6/4) = 1
        await Assert.That(SearchHelpers.FuzzyMatch("Heavy Assault Missile Launcher II", "Missle")).IsTrue();
    }

    [Test]
    public async Task FuzzyMatch_SingleCharWords_AreSkipped()
    {
        // Words split by separators that result in single-char fragments are skipped (word.Length < 2)
        // "I" from "Mark I" should not match against longer patterns via Levenshtein
        await Assert.That(SearchHelpers.FuzzyMatch("Mark I", "Zebra")).IsFalse();
    }

    // --- Empty/edge cases ---

    [Test]
    public async Task FuzzyMatch_EmptyPattern_ReturnsTrue()
    {
        // string.Contains with empty pattern returns true
        await Assert.That(SearchHelpers.FuzzyMatch("Drake", "")).IsTrue();
    }

    [Test]
    public async Task FuzzyMatch_EmptyText_EmptyPattern_ReturnsTrue()
    {
        await Assert.That(SearchHelpers.FuzzyMatch("", "")).IsTrue();
    }

    [Test]
    public async Task FuzzyMatch_EmptyText_NonEmptyPattern_ReturnsFalse()
    {
        await Assert.That(SearchHelpers.FuzzyMatch("", "Drake")).IsFalse();
    }
}
