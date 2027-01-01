namespace Bindery.Text.Typography;

/// <summary>Finds the <see cref="MarkPlace"/> of a straight quotation mark from the characters beside it.</summary>
internal static class MarkPlaces
{
    /// <summary>Characters after which a word starts: brackets, dashes and opening marks (<c>"'Tis</c>).</summary>
    private const string WordStartBefore = "([—–-/\"'‘“„‚»›";

    /// <summary>
    /// Characters after which a mark closes unless a word follows: punctuation, closing marks and dashes of broken-off
    /// speech (<c>…?'"</c>, <c>–'</c>).
    /// </summary>
    private const string ClosingAfter = ",.;:?!…’”“‘«‹\"'–—";

    /// <summary>Where the mark at <paramref name="index"/> of <paramref name="text"/> stands.</summary>
    public static MarkPlace Of(string text, int index)
    {
        ArgumentNullException.ThrowIfNull(text);

        var before = index > 0 ? text[index - 1] : ' ';
        var after = index + 1 < text.Length ? text[index + 1] : ' ';

        if (char.IsLetter(before) && char.IsLetter(after))
        {
            return MarkPlace.BetweenLetters;
        }

        var startsWord = char.IsWhiteSpace(before) || WordStartBefore.Contains(before, StringComparison.Ordinal);

        if (startsWord && char.IsDigit(after))
        {
            return MarkPlace.BeforeDigit;
        }

        if (startsWord && char.IsLetter(after))
        {
            return MarkPlace.BeforeWord;
        }

        var endsWord = char.IsLetterOrDigit(before) || ClosingAfter.Contains(before, StringComparison.Ordinal);

        return endsWord && !char.IsLetterOrDigit(after) ? MarkPlace.AfterWord : MarkPlace.Unclear;
    }
}
