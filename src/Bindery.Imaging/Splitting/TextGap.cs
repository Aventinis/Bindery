namespace Bindery.Imaging.Splitting;

/// <summary>
/// A strip of blank paper between the text of two pages, in columns of the analysed image. A split anywhere
/// inside it cuts no text.
/// </summary>
internal readonly record struct TextGap(int Left, int Right)
{
    public int Width => Right - Left;

    public double Centre => (Left + Right) / 2.0;
}
