namespace Bindery.Text.ReadingOrder;

/// <summary>
/// Joins the pieces of one region into rows: a piece continues a row if the facing ends – the last word of
/// the piece on the left and the first word of the piece on the right – lie at the same height, and no piece
/// of the row covers it side by side. Comparing the ends instead of whole lines keeps the pieces of a line
/// together that curves at the gutter. A drop cap – a large first letter beside several lines – goes in front
/// of the first line next to it.
/// </summary>
internal static class RowBuilder
{
    /// <summary>Facing ends belong together if they share at least this share of the lower one's height.</summary>
    private const double MinEndOverlap = 0.5;

    /// <summary>Pieces of one row may overlap side by side by this many line heights (rounding of the boxes).</summary>
    private const double SideOverlapTolerance = 0.2;

    /// <summary>A drop cap is at least this many line heights tall …</summary>
    private const double DropCapHeight = 1.8;

    /// <summary>… and holds at most this many characters.</summary>
    private const int DropCapLength = 2;

    /// <summary>Returns the text of the region's rows, top to bottom, one row per line.</summary>
    public static List<string> Rows(IReadOnlyList<TextPiece> pieces, double lineHeight)
    {
        ArgumentNullException.ThrowIfNull(pieces);

        var dropCaps = pieces.Where(piece => IsDropCap(piece, lineHeight)).ToList();
        var rows = new List<List<TextPiece>>();

        foreach (var piece in pieces.Except(dropCaps).OrderBy(piece => piece.Bounds.Width).Reverse())
        {
            var row = BestRow(rows, piece, lineHeight);

            if (row is null)
            {
                rows.Add([piece]);
            }
            else
            {
                row.Add(piece);
            }
        }

        var ordered = rows.OrderBy(row => row.Average(piece => piece.MidY)).ToList();
        var texts = ordered.Select(RowText).ToList();

        foreach (var dropCap in dropCaps)
        {
            PlaceDropCap(dropCap, ordered, texts);
        }

        return texts;
    }

    private static bool IsDropCap(TextPiece piece, double lineHeight)
    {
        return piece.Bounds.Height >= DropCapHeight * lineHeight && piece.Text.Length <= DropCapLength;
    }

    /// <summary>The row the piece continues best, or <see langword="null"/>.</summary>
    private static List<TextPiece>? BestRow(List<List<TextPiece>> rows, TextPiece piece, double lineHeight)
    {
        List<TextPiece>? best = null;
        var bestOverlap = 0.0;
        var tolerance = SideOverlapTolerance * lineHeight;

        foreach (var row in rows)
        {
            if (row.Any(other => other.Bounds.HorizontalOverlap(piece.Bounds) > tolerance))
            {
                continue;
            }

            var overlap = EndOverlap(row, piece);

            if (overlap >= MinEndOverlap && overlap > bestOverlap)
            {
                best = row;
                bestOverlap = overlap;
            }
        }

        return best;
    }

    /// <summary>How well the piece's end meets the facing end of its neighbour in the row, as a share of height.</summary>
    private static double EndOverlap(List<TextPiece> row, TextPiece piece)
    {
        var left = row.Where(other => other.Bounds.Right <= piece.Bounds.Left + 1).MaxBy(other => other.Bounds.Right);
        var right = row.Where(other => other.Bounds.Left >= piece.Bounds.Right - 1).MinBy(other => other.Bounds.Left);
        var overlap = 0.0;

        if (left is not null)
        {
            overlap = Math.Max(overlap, Share(left.End, piece.Start));
        }

        if (right is not null)
        {
            overlap = Math.Max(overlap, Share(piece.End, right.Start));
        }

        return overlap;
    }

    private static double Share(PieceBox first, PieceBox second)
    {
        return (double)first.VerticalOverlap(second) / Math.Max(1, Math.Min(first.Height, second.Height));
    }

    private static string RowText(List<TextPiece> row)
    {
        return string.Join(' ', row.OrderBy(piece => piece.Bounds.Left).Select(piece => piece.Text));
    }

    /// <summary>Puts the drop cap in front of the first row beside it, or keeps it as a row of its own.</summary>
    private static void PlaceDropCap(TextPiece dropCap, List<List<TextPiece>> rows, List<string> texts)
    {
        for (var index = 0; index < rows.Count; index++)
        {
            var isBeside = rows[index].Any(piece => piece.Bounds.VerticalOverlap(dropCap.Bounds) > 0
                && piece.Bounds.Left >= dropCap.Bounds.Right - 1);

            if (isBeside)
            {
                texts[index] = dropCap.Text + texts[index];

                return;
            }
        }

        texts.Add(dropCap.Text);
    }
}
