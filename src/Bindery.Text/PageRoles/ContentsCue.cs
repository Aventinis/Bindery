using Bindery.Core.Ocr;
using Bindery.Text.Contents;

namespace Bindery.Text.PageRoles;

/// <summary>
/// Recognizes the printed table of contents: many lines end in a page number that stands apart from its title
/// (<see cref="ContentsEntryFinder"/>).
/// </summary>
internal static class ContentsCue
{
    /// <summary>At least this many entries …</summary>
    private const int MinEntries = 5;

    /// <summary>… and this share of the lines that hold letters.</summary>
    private const double MinEntryShare = 0.2;

    public static bool IsContents(IReadOnlyList<OcrLine> lines, double lineHeight)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var entries = ContentsEntryFinder.Find(lines, lineHeight).Count;
        var withLetters = lines.Count(line => line.Text.Any(char.IsLetter));

        return entries >= MinEntries && entries >= MinEntryShare * withLetters;
    }
}
