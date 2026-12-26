using System.Text;

namespace Bindery.Text.PostProcessing;

/// <summary>
/// Compares short lines such as running headers despite recognition errors: only their letters count, in
/// lower case, and a page number at either end is ignored.
/// </summary>
internal static class TextSimilarity
{
    /// <summary>The letters of <paramref name="text"/> in lower case, without a page number at its start or end.</summary>
    public static string Key(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var tokens = text.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

        if (tokens.Count > 1 && PageNumberPattern.IsPageNumber(tokens[^1]))
        {
            tokens.RemoveAt(tokens.Count - 1);
        }

        if (tokens.Count > 1 && PageNumberPattern.IsPageNumber(tokens[0]))
        {
            tokens.RemoveAt(0);
        }

        var key = new StringBuilder();

        foreach (var character in string.Concat(tokens))
        {
            if (char.IsLetter(character))
            {
                key.Append(char.ToLowerInvariant(character));
            }
        }

        return key.ToString();
    }

    /// <summary>1 for equal keys, 0 for keys without anything in common: 1 − edit distance / longer length.</summary>
    public static double Ratio(string first, string second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);

        var length = Math.Max(first.Length, second.Length);

        return length == 0 ? 1 : 1 - (double)EditDistance(first, second) / length;
    }

    /// <summary>The Levenshtein distance, with two rows of memory.</summary>
    private static int EditDistance(string first, string second)
    {
        var previous = new int[second.Length + 1];
        var current = new int[second.Length + 1];

        for (var column = 0; column <= second.Length; column++)
        {
            previous[column] = column;
        }

        for (var row = 1; row <= first.Length; row++)
        {
            current[0] = row;

            for (var column = 1; column <= second.Length; column++)
            {
                var substitution = previous[column - 1] + (first[row - 1] == second[column - 1] ? 0 : 1);
                current[column] = Math.Min(substitution, Math.Min(previous[column], current[column - 1]) + 1);
            }

            (previous, current) = (current, previous);
        }

        return previous[second.Length];
    }
}
