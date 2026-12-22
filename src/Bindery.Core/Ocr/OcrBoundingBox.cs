namespace Bindery.Core.Ocr;

/// <summary>
/// Axis-aligned rectangle in image pixels, origin at the top left.
/// </summary>
public readonly record struct OcrBoundingBox(int Left, int Top, int Width, int Height)
{
    public int Right => Left + Width;

    public int Bottom => Top + Height;
}
