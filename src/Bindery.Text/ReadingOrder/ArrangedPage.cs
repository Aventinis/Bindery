using Bindery.Core.Ocr;

namespace Bindery.Text.ReadingOrder;

/// <summary>
/// A page's recognized lines in reading order: regions (<see cref="LayoutRegions"/>), each a list of rows
/// (<see cref="RowBuilder"/>). The engine's blocks are ignored; they often split a curved paragraph into
/// fragments that come out of order. A word the engine recognized twice where it split a line is dropped first
/// (<see cref="RepeatedWords"/>).
/// </summary>
/// <param name="LineHeight">The typical line height of the page (<see cref="ReadingOrder.LineHeight"/>).</param>
/// <param name="Regions">The regions in reading order, each with its rows top to bottom.</param>
internal sealed record ArrangedPage(double LineHeight, IReadOnlyList<IReadOnlyList<ArrangedRow>> Regions)
{
    public static ArrangedPage From(OcrResult recognition)
    {
        ArgumentNullException.ThrowIfNull(recognition);

        var lines = RepeatedWords.Remove([.. recognition.Blocks.SelectMany(block => block.Lines)]);
        var pieces = lines
            .Select(TextPiece.From)
            .Where(piece => piece.Text.Length > 0 && piece.Bounds.Height > 0)
            .ToList();

        if (pieces.Count == 0)
        {
            return new ArrangedPage(1, []);
        }

        var lineHeight = ReadingOrder.LineHeight.Typical(pieces);
        var regions = LayoutRegions.Split(pieces, lineHeight)
            .Select(region => RowBuilder.Rows(region, lineHeight))
            .ToList();

        return new ArrangedPage(lineHeight, regions);
    }
}
