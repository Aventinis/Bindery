using Bindery.Core.Ocr;

namespace Bindery.Text.ReadingOrder;

/// <summary>
/// A recognized line or a piece of one. Besides its rectangle it keeps the rectangles of its first and last
/// word: a line that curves at the gutter has a tall rectangle, but its words stay flat, so the ends show
/// where the line continues.
/// </summary>
/// <param name="Text">The recognized text.</param>
/// <param name="Bounds">The rectangle of the whole piece.</param>
/// <param name="Start">The rectangle of its first word (the whole piece without words).</param>
/// <param name="End">The rectangle of its last word.</param>
/// <param name="MidY">The mean vertical middle of its words: where the piece lies on the page.</param>
/// <param name="WordHeight">The median height of its words.</param>
internal sealed record TextPiece(string Text, PieceBox Bounds, PieceBox Start, PieceBox End, double MidY, double WordHeight)
{
    public static TextPiece From(OcrLine line)
    {
        ArgumentNullException.ThrowIfNull(line);

        var bounds = PieceBox.From(line.Bounds);
        var words = line.Words.Select(word => PieceBox.From(word.Bounds)).Where(box => box.Height > 0).OrderBy(box => box.Left).ToList();

        if (words.Count == 0)
        {
            return new TextPiece(line.Text.Trim(), bounds, bounds, bounds, bounds.MidY, bounds.Height);
        }

        var heights = words.Select(box => box.Height).Order().ToList();

        return new TextPiece(line.Text.Trim(), bounds, words[0], words[^1], words.Average(box => box.MidY), heights[heights.Count / 2]);
    }
}
