namespace Bindery.Text.Typography;

/// <summary>
/// Turns the hyphens the recognition returns for printed dashes into en dashes (#97): a hyphen after a space and
/// before a space, the end of the text, a punctuation mark or a closing quotation mark (<c>Anna - Ben</c>,
/// <c>wait -?</c>). The spaces stay, so each hyphen is replaced by exactly one character and the text keeps its
/// length. Hyphens inside or at the edge of a word (<c>Nord- und Südhalle</c>), between numbers (<c>5 - 3</c>, a
/// range or a minus) and in <c>--</c> stay.
/// </summary>
internal static class Dashes
{
    private const char Hyphen = '-';

    private const char EnDash = '–';

    /// <summary>Marks that may follow a dash directly: punctuation and closing quotation marks.</summary>
    private const string Followers = "?!,.;:'\"’”‘“«‹)";

    /// <summary>Returns <paramref name="text"/> with en dashes where it has dash hyphens.</summary>
    public static string Typeset(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (!text.Contains(" -", StringComparison.Ordinal))
        {
            return text;
        }

        var characters = text.ToCharArray();

        for (var index = 1; index < text.Length; index++)
        {
            if (text[index] == Hyphen && IsDash(text, index))
            {
                characters[index] = EnDash;
            }
        }

        return new string(characters);
    }

    private static bool IsDash(string text, int index)
    {
        if (text[index - 1] != ' ')
        {
            return false;
        }

        if (index == text.Length - 1)
        {
            return true;
        }

        var next = text[index + 1];

        if (next == ' ')
        {
            return !IsBetweenNumbers(text, index);
        }

        return Followers.Contains(next, StringComparison.Ordinal);
    }

    private static bool IsBetweenNumbers(string text, int index)
    {
        return index >= 2
            && index + 2 < text.Length
            && char.IsDigit(text[index - 2])
            && char.IsDigit(text[index + 2]);
    }
}
