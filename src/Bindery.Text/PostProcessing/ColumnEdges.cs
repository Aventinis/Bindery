using Bindery.Text.ReadingOrder;

namespace Bindery.Text.PostProcessing;

/// <summary>
/// The left and right edge of a column of rows. In a photo taken at an angle the edges of a justified column
/// are straight but slanted, so each edge is a line through two points: the end of one row of the upper and
/// one of the lower half of the column. That row is the one at <see cref="EdgeQuantile"/> of the rows' ends,
/// counted from the outside – a few rows that stick out (a wide heading) do not move the edge, indented or
/// short rows do not either.
/// A column of fewer than <see cref="MinSlantedRows"/> rows gets upright edges.
/// </summary>
internal readonly record struct ColumnEdges(ColumnEdge Left, ColumnEdge Right)
{
    private const double EdgeQuantile = 0.1;

    private const int MinSlantedRows = 8;

    public static ColumnEdges Of(IReadOnlyList<ArrangedRow> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);

        if (rows.Count == 0)
        {
            return new ColumnEdges(ColumnEdge.Upright(0), ColumnEdge.Upright(0));
        }

        if (rows.Count < MinSlantedRows)
        {
            return new ColumnEdges(ColumnEdge.Upright(LeftEnd(rows).Bounds.Left), ColumnEdge.Upright(RightEnd(rows).Bounds.Right));
        }

        var ordered = rows.OrderBy(row => row.Bounds.MidY).ToList();
        var upper = ordered.Take(ordered.Count / 2).ToList();
        var lower = ordered.Skip(ordered.Count / 2).ToList();

        return new ColumnEdges(
            LeftEdge(LeftEnd(upper), LeftEnd(lower)),
            RightEdge(RightEnd(upper), RightEnd(lower)));
    }

    /// <summary>The row whose left end marks the edge.</summary>
    private static ArrangedRow LeftEnd(IReadOnlyList<ArrangedRow> rows)
    {
        var ordered = rows.OrderBy(row => row.Bounds.Left).ToList();

        return ordered[(int)(EdgeQuantile * (ordered.Count - 1))];
    }

    /// <summary>The row whose right end marks the edge.</summary>
    private static ArrangedRow RightEnd(IReadOnlyList<ArrangedRow> rows)
    {
        var ordered = rows.OrderByDescending(row => row.Bounds.Right).ToList();

        return ordered[(int)(EdgeQuantile * (ordered.Count - 1))];
    }

    private static ColumnEdge LeftEdge(ArrangedRow upper, ArrangedRow lower)
    {
        return ColumnEdge.Through(upper.Bounds.MidY, upper.Bounds.Left, lower.Bounds.MidY, lower.Bounds.Left);
    }

    private static ColumnEdge RightEdge(ArrangedRow upper, ArrangedRow lower)
    {
        return ColumnEdge.Through(upper.Bounds.MidY, upper.Bounds.Right, lower.Bounds.MidY, lower.Bounds.Right);
    }
}
