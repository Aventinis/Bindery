using System.Text;

namespace Bindery.Text.Typography;

/// <summary>
/// Turns the three dots the recognition returns for a printed ellipsis into <c>…</c> (#97); four dots are an
/// ellipsis and a full stop (<c>….</c>). Two dots and longer runs (leaders in a list of contents) stay. The text
/// gets two characters shorter for each ellipsis.
/// </summary>
internal static class Ellipses
{
    private const char Dot = '.';

    private const char Ellipsis = '…';

    /// <summary>Returns <paramref name="text"/> with <c>…</c> where it has an ellipsis of dots.</summary>
    public static string Typeset(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (!text.Contains("...", StringComparison.Ordinal))
        {
            return text;
        }

        var result = new StringBuilder(text.Length);
        var index = 0;

        while (index < text.Length)
        {
            var run = RunLength(text, index);

            if (run is 3 or 4)
            {
                result.Append(Ellipsis).Append(Dot, run - 3);
            }
            else
            {
                result.Append(text, index, Math.Max(run, 1));
            }

            index += Math.Max(run, 1);
        }

        return result.ToString();
    }

    /// <summary>The number of dots starting at <paramref name="index"/>.</summary>
    private static int RunLength(string text, int index)
    {
        var end = index;

        while (end < text.Length && text[end] == Dot)
        {
            end++;
        }

        return end - index;
    }
}
