using System;

namespace EveOnline.Industry.Helpers;

/// <summary>
/// Computes the Levenshtein edit distance between two strings using the
/// Wagner-Fischer algorithm with two-row space optimization.
/// Time: O(m*n), Space: O(min(m,n)).
/// </summary>
public static class LevenshteinDistance
{
    /// <summary>
    /// Computes the minimum number of single-character edits (insertions,
    /// deletions, or substitutions) required to transform <paramref name="source"/>
    /// into <paramref name="target"/>. Case-insensitive.
    /// </summary>
    public static int Compute(ReadOnlySpan<char> source, ReadOnlySpan<char> target)
    {
        // Strip common prefix — these characters don't affect the distance
        while (source.Length > 0 && target.Length > 0 &&
               char.ToLowerInvariant(source[0]) == char.ToLowerInvariant(target[0]))
        {
            source = source[1..];
            target = target[1..];
        }

        // Strip common suffix
        while (source.Length > 0 && target.Length > 0 &&
               char.ToLowerInvariant(source[^1]) == char.ToLowerInvariant(target[^1]))
        {
            source = source[..^1];
            target = target[..^1];
        }

        var m = source.Length;
        var n = target.Length;

        if (m == 0) return n;
        if (n == 0) return m;

        // Use the shorter string for the row arrays to minimize memory
        if (m > n)
        {
            var temp = source;
            source = target;
            target = temp;
            (m, n) = (n, m);
        }

        // Two-row optimization: previous row and current row, each of length m+1
        var v0 = new int[m + 1];
        var v1 = new int[m + 1];

        // Initialize: distance from empty string to source[0..i] is i
        for (var i = 0; i <= m; i++)
            v0[i] = i;

        for (var j = 0; j < n; j++)
        {
            v1[0] = j + 1;
            var targetChar = char.ToLowerInvariant(target[j]);

            for (var i = 0; i < m; i++)
            {
                var cost = char.ToLowerInvariant(source[i]) == targetChar ? 0 : 1;

                var deletion = v0[i + 1] + 1;     // delete from source
                var insertion = v1[i] + 1;         // insert into source
                var substitution = v0[i] + cost;   // substitute

                v1[i + 1] = Math.Min(deletion, Math.Min(insertion, substitution));
            }

            // Swap rows
            (v0, v1) = (v1, v0);
        }

        return v0[m];
    }

    /// <summary>
    /// Returns true if the edit distance between <paramref name="source"/> and
    /// <paramref name="target"/> is at most <paramref name="maxDistance"/>.
    /// Includes a fast length-difference check to avoid unnecessary computation.
    /// </summary>
    public static bool IsWithinDistance(ReadOnlySpan<char> source, ReadOnlySpan<char> target, int maxDistance)
    {
        if (Math.Abs(source.Length - target.Length) > maxDistance)
            return false;

        return Compute(source, target) <= maxDistance;
    }
}
