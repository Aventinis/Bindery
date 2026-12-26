namespace Bindery.Text.PostProcessing;

/// <summary>
/// Joins the lines of a paragraph into one: with a space, or – at a hyphen – as <see cref="Hyphenation"/> decides.
/// A dash at a line's end is punctuation, not a hyphen, and keeps its space.
/// </summary>
internal static class LineJoiner
{
    public static string Join(IReadOnlyList<string> lines, BookVocabulary vocabulary)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(vocabulary);

        var text = string.Empty;

        foreach (var line in lines.Select(line => line.Trim()).Where(line => line.Length > 0))
        {
            if (text.Length == 0)
            {
                text = line;
            }
            else if (Hyphenation.EndsWithHyphen(text))
            {
                text = Hyphenation.Join(text, line, vocabulary);
            }
            else
            {
                text = text + " " + line;
            }
        }

        return text;
    }
}
