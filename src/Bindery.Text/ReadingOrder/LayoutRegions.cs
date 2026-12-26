namespace Bindery.Text.ReadingOrder;

/// <summary>
/// Cuts a page into regions that are read one after the other: first into bands at wide horizontal gaps
/// (heading, body, page number), then each band into columns at a vertical gap that no line crosses. A band is
/// only cut into columns if every column holds running text: the short page numbers next to the titles of a
/// table of contents belong to the titles' rows, not to a column of their own.
/// </summary>
internal static class LayoutRegions
{
    /// <summary>A vertical gap of at least this many line heights separates bands.</summary>
    private const double BandGap = 0.9;

    /// <summary>A horizontal gap of at least this many line heights can separate columns.</summary>
    private const double ColumnGap = 1.5;

    /// <summary>A column holds running text if its typical piece is at least this many line heights wide.</summary>
    private const double ProseWidth = 6;

    /// <summary>Returns the regions in reading order; <paramref name="lineHeight"/> is the typical line height.</summary>
    public static List<List<TextPiece>> Split(IReadOnlyList<TextPiece> pieces, double lineHeight)
    {
        ArgumentNullException.ThrowIfNull(pieces);

        var regions = new List<List<TextPiece>>();
        AddRegions(pieces, lineHeight, regions);

        return regions;
    }

    private static void AddRegions(IReadOnlyList<TextPiece> pieces, double lineHeight, List<List<TextPiece>> regions)
    {
        var bands = Bands(pieces, lineHeight);

        if (bands.Count > 1)
        {
            foreach (var band in bands)
            {
                AddRegions(band, lineHeight, regions);
            }

            return;
        }

        var columns = Columns(pieces, lineHeight);

        if (columns.Count > 1 && columns.All(column => IsProse(column, lineHeight)))
        {
            foreach (var column in columns)
            {
                AddRegions(column, lineHeight, regions);
            }

            return;
        }

        regions.Add([.. pieces]);
    }

    /// <summary>The pieces grouped at vertical gaps, top to bottom.</summary>
    private static List<List<TextPiece>> Bands(IReadOnlyList<TextPiece> pieces, double lineHeight)
    {
        var bands = new List<List<TextPiece>>();
        var bottom = int.MinValue;

        foreach (var piece in pieces.OrderBy(piece => piece.Bounds.Top))
        {
            if (bands.Count == 0 || piece.Bounds.Top - bottom >= BandGap * lineHeight)
            {
                bands.Add([]);
                bottom = int.MinValue;
            }

            bands[^1].Add(piece);
            bottom = Math.Max(bottom, piece.Bounds.Bottom);
        }

        return bands;
    }

    /// <summary>The pieces grouped at horizontal gaps that no piece crosses, left to right.</summary>
    private static List<List<TextPiece>> Columns(IReadOnlyList<TextPiece> pieces, double lineHeight)
    {
        var columns = new List<List<TextPiece>>();
        var right = int.MinValue;

        foreach (var piece in pieces.OrderBy(piece => piece.Bounds.Left))
        {
            if (columns.Count == 0 || piece.Bounds.Left - right >= ColumnGap * lineHeight)
            {
                columns.Add([]);
                right = int.MinValue;
            }

            columns[^1].Add(piece);
            right = Math.Max(right, piece.Bounds.Right);
        }

        return columns;
    }

    private static bool IsProse(List<TextPiece> column, double lineHeight)
    {
        var widths = column.Select(piece => (double)piece.Bounds.Width).Order().ToList();

        return widths[widths.Count / 2] >= ProseWidth * lineHeight;
    }
}
