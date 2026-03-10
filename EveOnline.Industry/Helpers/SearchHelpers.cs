using System;

namespace EveOnline.Industry.Helpers;

public static class SearchHelpers
{
    private static readonly char[] WordSeparators = [' ', '>', '|', '&', '-', ',', '.', '(', ')', '/'];

    /// <summary>
    /// Fuzzy match using case-insensitive substring containment with Levenshtein
    /// distance fallback for typo tolerance. Returns true if:
    /// 1. <paramref name="text"/> contains <paramref name="pattern"/> as a substring (exact), OR
    /// 2. Any word in <paramref name="text"/> is within Levenshtein edit distance
    ///    threshold of <paramref name="pattern"/> (handles typos like "Drke" → "Drake").
    /// </summary>
    public static bool FuzzyMatch(string text, string pattern)
    {
        // Fast path: exact substring match (handles prefixes, infixes, suffixes)
        if (text.Contains(pattern, StringComparison.OrdinalIgnoreCase))
            return true;

        // Patterns shorter than 3 characters produce too many false positives
        // with Levenshtein — only use substring match for those
        if (pattern.Length < 3)
            return false;

        // Allow 1 edit per 4 characters of the pattern (minimum 1)
        var threshold = Math.Max(1, pattern.Length / 4);

        // Check each word in the text for a close Levenshtein match
        var words = text.Split(WordSeparators, StringSplitOptions.RemoveEmptyEntries);
        foreach (var word in words)
        {
            if (word.Length < 2)
                continue;

            if (LevenshteinDistance.IsWithinDistance(word, pattern, threshold))
                return true;
        }

        return false;
    }
}
