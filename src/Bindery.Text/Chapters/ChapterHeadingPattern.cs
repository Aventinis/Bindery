using System.Text.RegularExpressions;

namespace Bindery.Text.Chapters;

/// <summary>
/// Recognizes the printed headings of chapters and similar parts of a book in German and English: a part word
/// with a number (<c>Kapitel 3</c>, <c>CHAPTER XII</c>, <c>Part One</c>, <c>Zweites Buch</c>), a part that needs
/// no number (<c>Prolog</c>, <c>Epilogue</c>, <c>Vorwort</c>), each optionally followed by a short title, and a
/// heading that is only a number (<c>3</c>, <c>XII</c>). Of these, a numbered part of the book (<c>Part One</c>,
/// <c>Zweiter Teil</c>, <c>Buch III</c>) is a part heading: it holds the chapters after it.
/// </summary>
internal static partial class ChapterHeadingPattern
{
    /// <summary>A heading is short; a longer paragraph is running text even if it starts with "Chapter".</summary>
    public const int MaxWords = 10;

    private const string PartWord = "kapitel|chapter|teil|part|buch|book|akt|act|abschnitt|section";

    /// <summary>
    /// The words of <see cref="PartWord"/> that name a part of the book holding chapters. Acts and sections are left
    /// out: they are as often the chapters themselves.
    /// </summary>
    private const string BookPartWord = "teil|part|buch|book";

    /// <summary>A roman numeral up to 399 (matched without regard to case).</summary>
    private const string Roman = "(?=[ivxlc])c{0,3}(?:xc|xl|l?x{0,3})(?:ix|iv|v?i{0,3})";

    private const string Numeral =
        @"\d{1,3}|" + Roman
        + "|eins|zwei|drei|vier|fünf|sechs|sieben|acht|neun|zehn|elf|zwölf|dreizehn|vierzehn|fünfzehn|sechzehn"
        + "|siebzehn|achtzehn|neunzehn|zwanzig|dreißig|vierzig|fünfzig"
        + "|(?:ein|zwei|drei|vier|fünf|sechs|sieben|acht|neun)und(?:zwanzig|dreißig|vierzig|fünfzig)"
        + "|one|two|three|four|five|six|seven|eight|nine|ten|eleven|twelve|thirteen|fourteen|fifteen|sixteen"
        + "|seventeen|eighteen|nineteen|twenty|thirty|forty|fifty"
        + "|(?:twenty|thirty|forty)-(?:one|two|three|four|five|six|seven|eight|nine)";

    private const string Ordinal =
        @"(?:erst|zweit|dritt|viert|fünft|sechst|siebt|acht|neunt|zehnt|elft|zwölft|letzt)e[snr]?"
        + "|first|second|third|fourth|fifth|sixth|seventh|eighth|ninth|tenth|eleventh|twelfth|last";

    private const string StandalonePart =
        "prolog|prologue|epilog|epilogue|vorwort|nachwort|einleitung|einführung|introduction|preface|foreword"
        + "|afterword|vorspiel|nachspiel|zwischenspiel|prelude|interlude|anhang|appendix|nachbemerkung";

    /// <summary>
    /// Words after the number that make it a mention of a series rather than a heading ("Book One of …").
    /// </summary>
    private const string SeriesWord = "of|from|in|von|aus|der|des|einer|eines";

    /// <summary>Whether <paramref name="text"/> is the heading of a chapter or similar part.</summary>
    public static bool IsChapterHeading(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var trimmed = text.Trim();
        var words = trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        if (words.Length == 0 || words.Length > MaxWords || EndsLikeASentence(trimmed, words.Length))
        {
            return false;
        }

        return NumberedPart().IsMatch(trimmed) || OrdinalPart().IsMatch(trimmed) || Standalone().IsMatch(trimmed);
    }

    /// <summary>
    /// Whether <paramref name="text"/> is the heading of a numbered part of the book that holds chapters, such as
    /// <c>Part Two</c>, <c>Zweiter Teil</c> or <c>BUCH III: Die Rückkehr</c>.
    /// </summary>
    public static bool IsPartHeading(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (!IsChapterHeading(text))
        {
            return false;
        }

        var trimmed = text.Trim();

        return NumberedBookPart().IsMatch(trimmed) || OrdinalBookPart().IsMatch(trimmed);
    }

    /// <summary>Whether <paramref name="text"/> is only a chapter number, arabic or roman.</summary>
    public static bool IsNumber(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        return NumberOnly().IsMatch(text.Trim());
    }

    /// <summary>
    /// A sentence of more than a few words is running text ("Chapter 3 tells how …."); a heading may end with a
    /// dot after its number ("Kapitel 3.").
    /// </summary>
    private static bool EndsLikeASentence(string text, int wordCount)
    {
        return wordCount > 3 && text[^1] is '.' or '!' or '?' or ',' or ';';
    }

    [GeneratedRegex($@"^(?:{PartWord})\s+(?:{Numeral})(?:$|[\s.:–—\-])(?!\s*(?:{SeriesWord})\b)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NumberedPart();

    [GeneratedRegex($@"^(?:{Ordinal})\s+(?:{PartWord})(?:$|[\s.:–—\-])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex OrdinalPart();

    [GeneratedRegex($@"^(?:{BookPartWord})\s+(?:{Numeral})(?:$|[\s.:–—\-])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NumberedBookPart();

    [GeneratedRegex($@"^(?:{Ordinal})\s+(?:{BookPartWord})(?:$|[\s.:–—\-])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex OrdinalBookPart();

    [GeneratedRegex($@"^(?:{StandalonePart})(?:$|[\s.:–—\-])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Standalone();

    [GeneratedRegex($@"^[\s\-–—.·]*(?:\d{{1,3}}|{Roman})[\s\-–—.·]*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NumberOnly();
}
