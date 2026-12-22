using SkiaSharp;

namespace Bindery.Imaging.Splitting;

/// <summary>
/// The brightness (0–255) of every pixel of a small image, row by row.
/// </summary>
internal sealed class LuminanceImage
{
    private readonly float[] _values;

    public LuminanceImage(int width, int height, float[] values)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        ArgumentNullException.ThrowIfNull(values);

        if (values.Length != width * height)
        {
            throw new ArgumentException("The number of values does not match the size.", nameof(values));
        }

        Width = width;
        Height = height;
        _values = values;
    }

    public int Width { get; }

    public int Height { get; }

    public float this[int x, int y] => _values[(y * Width) + x];

    /// <summary>Converts a bitmap with the Rec. 601 luma weights.</summary>
    public static LuminanceImage FromBitmap(SKBitmap bitmap)
    {
        ArgumentNullException.ThrowIfNull(bitmap);

        var values = new float[bitmap.Width * bitmap.Height];
        var pixels = bitmap.Pixels;

        for (var index = 0; index < pixels.Length; index++)
        {
            var pixel = pixels[index];
            values[index] = (0.299f * pixel.Red) + (0.587f * pixel.Green) + (0.114f * pixel.Blue);
        }

        return new LuminanceImage(bitmap.Width, bitmap.Height, values);
    }
}
