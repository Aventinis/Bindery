using System.Text.RegularExpressions;
using Bindery.Core.Ocr;
using Bindery.Core.Text;
using Bindery.Text.ReadingOrder;

namespace Bindery.Text.Contents;

/// <inheritdoc cref="IContentsReader"/>
/// <remarks>
/// Entries are found like the contents page role finds them (<see cref="ContentsEntryFinder"/>) and ordered by
/// the height of their number, since the engine often reads the column of numbers as a block of its own. A title
/// keeps its words without leading or trailing dots; an entry without letters in its title or with a roman page
/// number is left out.
/// </remarks>
internal sealed partial class ContentsReader : IContentsReader
{
    public IReadOnlyList<ContentsEntry> Read(OcrResult recognition)
    {
        ArgumentNullException.ThrowIfNull(recognition);

        var lines = recognition.Blocks
            .SelectMany(block => block.Lines)
            .Where(line => line.Text.Trim().Length > 0 && line.Bounds.Height > 0)
            .ToList();

        if (lines.Count == 0)
        {
            return [];
        }

        var lineHeight = LineHeight.Typical(lines.Select(TextPiece.From).ToList());
        var entries = new List<ContentsEntry>();

        foreach (var line in ContentsEntryFinder.Find(lines, lineHeight).OrderBy(line => line.NumberBox.MidY))
        {
            var title = CleanTitle(line.Title);

            if (title.Any(char.IsLetter) && PrintedNumber.TryParse(line.Number, out var number))
            {
                entries.Add(new ContentsEntry(title, number));
            }
        }

        return entries;
    }

    /// <summary>The title without dots or dashes at its ends and with single spaces.</summary>
    private static string CleanTitle(string title)
    {
        return Spaces().Replace(title, " ").Trim().Trim('.', '·', '…', '_', '-', '–', '—', ' ');
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}
