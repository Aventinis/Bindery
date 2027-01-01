using SkiaSharp;

namespace Bindery.Imaging.Analysis;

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

    /// <summary>The brightness that <paramref name="share"/> of all pixels do not exceed (0 to 255).</summary>
    public float Percentile(double share)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(share);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(share, 1);

        var histogram = new int[256];

        foreach (var value in _values)
        {
            histogram[Math.Clamp((int)value, 0, histogram.Length - 1)]++;
        }

        var wanted = (long)Math.Ceiling(share * _values.Length);
        var seen = 0L;

        for (var level = 0; level < histogram.Length; level++)
        {
            seen += histogram[level];

            if (seen >= wanted)
            {
                return level;
            }
        }

        return histogram.Length - 1;
    }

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
