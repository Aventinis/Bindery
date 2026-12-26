using Bindery.Core.Ocr;
using Bindery.Core.Text;

namespace Bindery.Text.ReadingOrder;

/// <inheritdoc cref="IReadingOrder"/>
/// <remarks>
/// Uses only the positions of the recognized lines: the page is cut into regions (<see cref="LayoutRegions"/>),
/// and the pieces of each region are joined into rows (<see cref="RowBuilder"/>). The engine's blocks are
/// ignored; they often split a curved paragraph into fragments that come out of order.
/// </remarks>
internal sealed class ReadingOrderArranger : IReadingOrder
{
    /// <summary>Pieces with fewer characters (page numbers, drop caps) do not count for the typical word height.</summary>
    private const int MinTypicalLength = 3;

    public string Arrange(OcrResult recognition)
    {
        ArgumentNullException.ThrowIfNull(recognition);

        var pieces = recognition.Blocks
            .SelectMany(block => block.Lines)
            .Select(TextPiece.From)
            .Where(piece => piece.Text.Length > 0 && piece.Bounds.Height > 0)
            .ToList();

        if (pieces.Count == 0)
        {
            return string.Empty;
        }

        var lineHeight = TypicalHeight(pieces);
        var regions = LayoutRegions.Split(pieces, lineHeight);

        return string.Join("\n\n", regions.Select(region => string.Join('\n', RowBuilder.Rows(region, lineHeight))));
    }

    private static double TypicalHeight(List<TextPiece> pieces)
    {
        var typical = pieces.Where(piece => piece.Text.Length >= MinTypicalLength).ToList();
        var heights = (typical.Count > 0 ? typical : pieces).Select(piece => piece.WordHeight).Order().ToList();

        return heights[heights.Count / 2];
    }
}
