namespace Bindery.Text.PostProcessing;

/// <summary>
/// Quotation marks of British, American and German typesetting, told apart by where they stand: a mark at the start
/// of a word opens a quotation, a mark at the end of a word closes one. Apostrophes inside a word (<c>don't</c>) are
/// neither. The same glyph may open in one convention and close in another (<c>“</c>, <c>‘</c>).
/// </summary>
internal static class QuotationMarks
{
    private const string Opening = "'\"‘“»„›‚";

    private const string WordStartBefore = "([—–-";

    private const string SpeechEndBefore = ",?!";

    private const string ClosingAfterPunctuation = ",.;:?!…";

    /// <summary>The opening mark that pairs with each closing mark.</summary>
    private static readonly Dictionary<char, char> _openingOf = new()
    {
        ['\''] = '\'',
        ['"'] = '"',
        ['’'] = '‘',
        ['”'] = '“',
        ['«'] = '»',
        ['“'] = '„',
        ['‹'] = '›',
        ['‘'] = '‚',
    };

    /// <summary>The closing mark that pairs with each opening mark.</summary>
    private static readonly Dictionary<char, char> _closingOf = new()
    {
        ['\''] = '\'',
        ['"'] = '"',
        ['‘'] = '’',
        ['“'] = '”',
        ['»'] = '«',
        ['„'] = '“',
        ['›'] = '‹',
        ['‚'] = '‘',
    };

    /// <summary>Whether the character at <paramref name="index"/> opens a quotation: a mark before a word.</summary>
    public static bool IsOpeningAt(string text, int index)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (!Opening.Contains(text[index], StringComparison.Ordinal) || index + 1 >= text.Length)
        {
            return false;
        }

        var startsWord = index == 0 || char.IsWhiteSpace(text[index - 1]) || WordStartBefore.Contains(text[index - 1], StringComparison.Ordinal);

        return startsWord && char.IsLetterOrDigit(text[index + 1]);
    }

    /// <summary>
    /// Whether the character at <paramref name="index"/> closes something: a mark at the end of a word, after a letter,
    /// a digit or punctuation. A plural possessive (<c>the Joneses'</c>) counts too; see <see cref="IsSpeechEndAt"/>.
    /// </summary>
    public static bool IsClosingAt(string text, int index)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (!_openingOf.ContainsKey(text[index]) || index == 0)
        {
            return false;
        }

        var before = text[index - 1];
        var endsWord = index + 1 == text.Length || !char.IsLetterOrDigit(text[index + 1]);

        return endsWord && (char.IsLetterOrDigit(before) || ClosingAfterPunctuation.Contains(before, StringComparison.Ordinal));
    }

    /// <summary>
    /// Whether the character at <paramref name="index"/> closes spoken words before a speech tag or a question:
    /// a closing mark right after a comma, a question mark or an exclamation mark (<c>…,' said Anna</c>).
    /// </summary>
    public static bool IsSpeechEndAt(string text, int index)
    {
        return IsClosingAt(text, index) && SpeechEndBefore.Contains(text[index - 1], StringComparison.Ordinal);
    }

    /// <summary>
    /// Whether the closing mark at <paramref name="index"/> surely ends a quotation: after punctuation, or a mark that
    /// is never an apostrophe. A mark right after a letter may be a plural possessive.
    /// </summary>
    public static bool SurelyClosesAt(string text, int index)
    {
        return IsClosingAt(text, index)
            && (ClosingAfterPunctuation.Contains(text[index - 1], StringComparison.Ordinal) || text[index] is not ('\'' or '’'));
    }

    /// <summary>Whether a quotation is still open at the end of <paramref name="text"/>.</summary>
    public static bool EndsOpen(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var open = 0;

        for (var index = 0; index < text.Length; index++)
        {
            if (IsOpeningAt(text, index))
            {
                open++;
            }
            else if (open > 0 && SurelyClosesAt(text, index))
            {
                open--;
            }
        }

        return open > 0;
    }

    /// <summary>The closing mark that pairs with the opening mark <paramref name="opening"/>.</summary>
    public static char ClosingFor(char opening)
    {
        return _closingOf.TryGetValue(opening, out var closing)
            ? closing
            : throw new ArgumentOutOfRangeException(nameof(opening), opening, "Not an opening quotation mark.");
    }

    /// <summary>The opening mark that pairs with the closing mark <paramref name="closing"/>.</summary>
    public static char OpeningFor(char closing)
    {
        return _openingOf.TryGetValue(closing, out var opening)
            ? opening
            : throw new ArgumentOutOfRangeException(nameof(closing), closing, "Not a closing quotation mark.");
    }
}
