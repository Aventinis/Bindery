namespace Bindery.Text.PostProcessing;

/// <summary>Whether a line ends like a sentence, for text without positions.</summary>
internal static class SentenceEnd
{
    private const string EndMarks = ".!?…:";

    private const string ClosingMarks = "\"'”’»«)";

    public static bool IsAtEnd(string line)
    {
        ArgumentNullException.ThrowIfNull(line);

        var text = line.TrimEnd().TrimEnd(ClosingMarks.ToCharArray());

        return text.Length > 0 && EndMarks.Contains(text[^1], StringComparison.Ordinal);
    }
}
