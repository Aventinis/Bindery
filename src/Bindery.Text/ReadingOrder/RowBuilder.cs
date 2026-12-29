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

    /// <summary>Returns the region's rows, top to bottom.</summary>
    public static List<ArrangedRow> Rows(IReadOnlyList<TextPiece> pieces, double lineHeight)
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

        var arranged = rows
            .OrderBy(row => row.Average(piece => piece.MidY))
            .Select(Arrange)
            .ToList();

        foreach (var dropCap in dropCaps)
        {
            PlaceDropCap(dropCap, arranged, lineHeight);
        }

        return arranged;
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

    private static ArrangedRow Arrange(List<TextPiece> row)
    {
        var text = string.Join(' ', row.OrderBy(piece => piece.Bounds.Left).Select(piece => piece.Text));
        var bounds = new PieceBox(
            row.Min(piece => piece.Bounds.Left),
            row.Min(piece => piece.Bounds.Top),
            row.Max(piece => piece.Bounds.Right),
            row.Max(piece => piece.Bounds.Bottom));
        var heights = row.Select(piece => piece.WordHeight).Order().ToList();

        return new ArrangedRow(text, bounds, heights[heights.Count / 2]);
    }

    /// <summary>
    /// Puts the drop cap in front of the first row beside it, or keeps it as a row of its own. Every row beside
    /// it starts where it starts: those rows line up with the column below, they are not indented.
    /// </summary>
    private static void PlaceDropCap(TextPiece dropCap, List<ArrangedRow> rows, double lineHeight)
    {
        var placed = false;
        var tolerance = SideOverlapTolerance * lineHeight;

        for (var index = 0; index < rows.Count; index++)
        {
            var row = rows[index];
            var isBeside = row.Bounds.VerticalOverlap(dropCap.Bounds) > 0 && row.Bounds.Left >= dropCap.Bounds.Right - tolerance;

            if (!isBeside)
            {
                continue;
            }

            var bounds = row.Bounds with { Left = dropCap.Bounds.Left };
            var text = placed ? row.Text : dropCap.Text + row.Text;
            rows[index] = row with { Text = text, Bounds = bounds };
            placed = true;
        }

        if (!placed)
        {
            rows.Add(new ArrangedRow(dropCap.Text, dropCap.Bounds, dropCap.WordHeight));
        }
    }
}
