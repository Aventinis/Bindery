using SkiaSharp;

namespace Bindery.Imaging.Preparation;

/// <summary>
/// Measures the colour of every cell of an image: the average of the brighter half of its pixels. Ink, the
/// dark part of a pattern or a shadowed crease do not change the result, the colour of what lies around them
/// does.
/// </summary>
internal static class CellColours
{
    private const int BytesPerPixel = 4;

    /// <summary>Returns the colours row by row, <paramref name="columns"/> per row.</summary>
    public static CellColour[] Measure(SKBitmap image, int cellSize, int columns, int rows)
    {
        ArgumentNullException.ThrowIfNull(image);

        if (image.ColorType == SKColorType.Rgba8888)
        {
            return Measure(image.GetPixelSpan(), image.RowBytes, cellSize, columns, rows);
        }

        using var rgba = image.Copy(SKColorType.Rgba8888)
            ?? throw new InvalidOperationException("Converting the page for analysis failed.");

        return Measure(rgba.GetPixelSpan(), rgba.RowBytes, cellSize, columns, rows);
    }

    private static CellColour[] Measure(ReadOnlySpan<byte> pixels, int rowBytes, int cellSize, int columns, int rows)
    {
        var cells = new CellColour[columns * rows];
        var keys = new int[cellSize * cellSize];
        var offsets = new int[cellSize * cellSize];

        for (var row = 0; row < rows; row++)
        {
            for (var column = 0; column < columns; column++)
            {
                cells[(row * columns) + column] = MeasureCell(pixels, rowBytes, cellSize, column, row, keys, offsets);
            }
        }

        return cells;
    }

    private static CellColour MeasureCell(
        ReadOnlySpan<byte> pixels,
        int rowBytes,
        int cellSize,
        int column,
        int row,
        int[] keys,
        int[] offsets)
    {
        var count = 0;

        for (var y = row * cellSize; y < (row + 1) * cellSize; y++)
        {
            for (var x = column * cellSize; x < (column + 1) * cellSize; x++)
            {
                var offset = (y * rowBytes) + (x * BytesPerPixel);
                keys[count] = (299 * pixels[offset]) + (587 * pixels[offset + 1]) + (114 * pixels[offset + 2]);
                offsets[count] = offset;
                count++;
            }
        }

        // Sorting the offsets by brightness; the brighter half is the end of the arrays.
        Array.Sort(keys, offsets, 0, count);

        double red = 0;
        double green = 0;
        double blue = 0;
        var start = count / 2;

        for (var index = start; index < count; index++)
        {
            red += pixels[offsets[index]];
            green += pixels[offsets[index] + 1];
            blue += pixels[offsets[index] + 2];
        }

        var bright = count - start;

        return new CellColour(red / bright, green / bright, blue / bright);
    }
}
