namespace Bindery.Text.WordCheck;

/// <summary>
/// Typical misreadings of text recognition: letters it confuses with each other, such as a missing umlaut, "B" for
/// "ß" or "rn" for "m". Each pair applies in both directions.
/// </summary>
internal static class OcrConfusions
{
    private static readonly (string First, string Second)[] _pairs =
    [
        ("a", "ä"),
        ("o", "ö"),
        ("u", "ü"),
        ("A", "Ä"),
        ("O", "Ö"),
        ("U", "Ü"),
        ("B", "ß"),
        ("ß", "ss"),
        ("ii", "ü"),
        ("rn", "m"),
        ("l", "I"),
        ("l", "1"),
        ("li", "h"),
        ("cl", "d"),
        ("c", "e"),
        ("n", "u"),
        ("f", "t"),
    ];

    private static readonly (string From, string To)[] _replacements =
    [
        .. _pairs,
        .. _pairs.Select(pair => (pair.Second, pair.First)),
    ];

    /// <summary>
    /// Every word that <paramref name="word"/> becomes by undoing one misreading at one place, without duplicates
    /// and without the word itself.
    /// </summary>
    public static IEnumerable<string> Variants(string word)
    {
        ArgumentNullException.ThrowIfNull(word);

        var seen = new HashSet<string>(StringComparer.Ordinal) { word };

        foreach (var (from, to) in _replacements)
        {
            var start = word.IndexOf(from, StringComparison.Ordinal);

            while (start >= 0)
            {
                var variant = string.Concat(word.AsSpan(0, start), to, word.AsSpan(start + from.Length));

                if (seen.Add(variant))
                {
                    yield return variant;
                }

                start = word.IndexOf(from, start + 1, StringComparison.Ordinal);
            }
        }
    }
}
