using Bindery.Core.Ocr;

namespace Bindery.Text.ReadingOrder;

/// <summary>A rectangle in image pixels.</summary>
internal readonly record struct PieceBox(int Left, int Top, int Right, int Bottom)
{
    public int Width => Right - Left;

    public int Height => Bottom - Top;

    public double MidY => (Top + Bottom) / 2.0;

    public static PieceBox From(OcrBoundingBox box)
    {
        return new PieceBox(box.Left, box.Top, box.Right, box.Bottom);
    }

    /// <summary>How many pixels this box and <paramref name="other"/> share vertically (negative for a gap).</summary>
    public int VerticalOverlap(PieceBox other)
    {
        return Math.Min(Bottom, other.Bottom) - Math.Max(Top, other.Top);
    }

    /// <summary>How many pixels this box and <paramref name="other"/> share horizontally (negative for a gap).</summary>
    public int HorizontalOverlap(PieceBox other)
    {
        return Math.Min(Right, other.Right) - Math.Max(Left, other.Left);
    }
}
