namespace Bindery.Text.Typography;

/// <summary>
/// Replaces the straight marks of one text by typographic ones (#88), each by exactly one character:
/// <list type="bullet">
/// <item>between letters and before a number the single mark is an apostrophe: <c>don’t</c>, <c>’90s</c>;</item>
/// <item>before a word it is an apostrophe for an <see cref="Elisions">elision</see>, an opening <c>‘</c> in English
/// books if the word starts with a capital letter or a closing mark follows, otherwise it stays straight;</item>
/// <item>after a word it closes or marks a possessive – <c>’</c> in both – unless German low marks make <c>‘</c>
/// possible;</item>
/// <item>double marks open before a word and close after one: <c>“…”</c> in English, <c>„…“</c> in German books
/// that use low marks; German books with guillemets keep them straight.</item>
/// </list>
/// A mark whose role is unclear stays straight.
/// </summary>
internal static class StraightMarks
{
    private const char Single = '\'';

    private const char Double = '"';

    /// <summary>Returns <paramref name="text"/> with typographic marks for <paramref name="convention"/>.</summary>
    public static string Typeset(string text, TypographicConvention convention)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (text.AsSpan().IndexOfAny(Single, Double) < 0)
        {
            return text;
        }

        var characters = text.ToCharArray();

        for (var index = 0; index < text.Length; index++)
        {
            characters[index] = text[index] switch
            {
                Single => SingleMark(text, index, convention),
                Double => DoubleMark(text, index, convention),
                _ => text[index],
            };
        }

        return new string(characters);
    }

    private static char SingleMark(string text, int index, TypographicConvention convention)
    {
        return MarkPlaces.Of(text, index) switch
        {
            MarkPlace.BetweenLetters or MarkPlace.BeforeDigit => '’',
            MarkPlace.BeforeWord => SingleBeforeWord(text, index, convention),
            MarkPlace.AfterWord when convention is TypographicConvention.English or TypographicConvention.GermanGuillemets => '’',
            _ => Single,
        };
    }

    private static char SingleBeforeWord(string text, int index, TypographicConvention convention)
    {
        if (Elisions.IsAt(text, index + 1, convention))
        {
            return '’';
        }

        var opens = char.IsUpper(text[index + 1]) || IsClosedLater(text, index);

        return convention == TypographicConvention.English && opens ? '‘' : Single;
    }

    /// <summary>Whether a single mark after a word follows the one at <paramref name="index"/>.</summary>
    private static bool IsClosedLater(string text, int index)
    {
        for (var later = text.IndexOf(Single, index + 1); later >= 0; later = text.IndexOf(Single, later + 1))
        {
            if (MarkPlaces.Of(text, later) == MarkPlace.AfterWord)
            {
                return true;
            }
        }

        return false;
    }

    private static char DoubleMark(string text, int index, TypographicConvention convention)
    {
        return (MarkPlaces.Of(text, index), convention) switch
        {
            (MarkPlace.BeforeWord or MarkPlace.BeforeDigit, TypographicConvention.English) => '“',
            (MarkPlace.AfterWord, TypographicConvention.English) => '”',
            (MarkPlace.BeforeWord or MarkPlace.BeforeDigit, TypographicConvention.GermanLow) => '„',
            (MarkPlace.AfterWord, TypographicConvention.GermanLow) => '“',
            _ => Double,
        };
    }
}
