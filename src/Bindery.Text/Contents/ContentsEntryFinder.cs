using System.Text.RegularExpressions;
using Bindery.Core.Ocr;
using Bindery.Text.ReadingOrder;

namespace Bindery.Text.Contents;

/// <summary>
/// Finds the entries of a printed table of contents: lines that end in a page number standing apart from its
/// title – after a wide gap or a row of dots, in the same line or as a piece of its own beside the title. In
/// running text a number at the end of a line follows the previous word at normal word spacing.
/// </summary>
internal static partial class ContentsEntryFinder
{
    /// <summary>The gap between title and page number, in line heights.</summary>
    private const double MinGap = 1.5;

    /// <summary>
    /// A number beside its title lies at most this many line heights above or below it: near the gutter a curved
    /// page shifts the number column against the titles.
    /// </summary>
    private const double MaxLevelOffset = 1.5;

    /// <summary>Returns the entry lines of <paramref name="lines"/>, in the order of the lines.</summary>
    public static List<ContentsLine> Find(IReadOnlyList<OcrLine> lines, double lineHeight)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var words = lines.Select(Words).ToList();
        var entries = new List<ContentsLine>();

        foreach (var line in words)
        {
            if (Entry(line, words, lineHeight) is { } entry)
            {
                entries.Add(entry);
            }
        }

        return entries;
    }

    /// <summary>The entry of a line that ends in a page number set apart from the title before it, if any.</summary>
    private static ContentsLine? Entry(List<OcrWord> line, List<List<OcrWord>> lines, double lineHeight)
    {
        if (line.Count == 0 || !PageNumber().IsMatch(line[^1].Text))
        {
            return null;
        }

        var number = PieceBox.From(line[^1].Bounds);
        var title = line.Count > 1 ? line[..^1] : TitleBeside(number, lines, lineHeight);

        if (title is null || number.Left - PieceBox.From(title[^1].Bounds).Right < MinGap * lineHeight)
        {
            return null;
        }

        return new ContentsLine(string.Join(' ', title.Select(word => word.Text)), line[^1].Text, number);
    }

    /// <summary>The nearest line on the left that ends in letters and lies level with the number, if any.</summary>
    private static List<OcrWord>? TitleBeside(PieceBox number, List<List<OcrWord>> lines, double lineHeight)
    {
        var candidates = lines
            .Where(line => line.Count > 0 && line[^1].Text.Any(char.IsLetter))
            .Where(line => IsLevelLeftOf(PieceBox.From(line[^1].Bounds), number, lineHeight))
            .ToList();

        return candidates.Count == 0 ? null : candidates.MaxBy(line => PieceBox.From(line[^1].Bounds).Right);
    }

    private static bool IsLevelLeftOf(PieceBox end, PieceBox number, double lineHeight)
    {
        return end.Right <= number.Left && Math.Abs(end.MidY - number.MidY) <= MaxLevelOffset * lineHeight;
    }

    /// <summary>The words of a line from left to right without dot leaders; the whole line if it has no words.</summary>
    private static List<OcrWord> Words(OcrLine line)
    {
        var words = line.Words.Count > 0 ? line.Words : [new OcrWord(line.Text.Trim(), line.Bounds, line.Confidence)];

        return words
            .Where(word => word.Text.Length > 0 && !Leader().IsMatch(word.Text))
            .OrderBy(word => word.Bounds.Left)
            .ToList();
    }

    /// <summary>
    /// A page number: up to three digits – the engine often reads a 1 or a 0 as l, I, | or O, so these count if a
    /// digit is among them – or a lower- or upper-case Roman numeral of two letters or more.
    /// </summary>
    [GeneratedRegex("^((?=.*[0-9])[0-9lIO|]{1,3}|[ivxlc]{2,7}|[IVXLC]{2,7})$")]
    private static partial Regex PageNumber();

    /// <summary>A row of dots or dashes between title and page number.</summary>
    [GeneratedRegex("^[.·…_\\-–—]+$")]
    private static partial Regex Leader();
}
