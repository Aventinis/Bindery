namespace Bindery.Text.ReadingOrder;

/// <summary>
/// The typical height of a page's text, the unit all layout distances are measured in.
/// </summary>
internal static class LineHeight
{
    /// <summary>Pieces with fewer characters (page numbers, drop caps) do not count for the typical word height.</summary>
    private const int MinTypicalLength = 3;

    /// <summary>The median word height of the pieces with some text; of all pieces if none has.</summary>
    public static double Typical(IReadOnlyList<TextPiece> pieces)
    {
        ArgumentNullException.ThrowIfNull(pieces);

        if (pieces.Count == 0)
        {
            throw new ArgumentException("A page without pieces has no line height.", nameof(pieces));
        }

        var typical = pieces.Where(piece => piece.Text.Length >= MinTypicalLength).ToList();
        var heights = (typical.Count > 0 ? typical : pieces).Select(piece => piece.WordHeight).Order().ToList();

        return heights[heights.Count / 2];
    }
}
