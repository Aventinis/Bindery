using SkiaSharp;

namespace Bindery.Imaging.Tests.Infrastructure;

/// <summary>
/// Draws synthetic photos of an open book: background, two pages with lines of "words" (dark bars), a
/// shadowed fold and optional noise. No real book content is used.
/// </summary>
internal static class DoublePageImages
{
    private const int LineSpacing = 22;
    private const int LineHeight = 9;
    private const int WordGap = 10;

    /// <summary>Draws the upright photo described by <paramref name="spec"/>. The caller disposes it.</summary>
    public static SKBitmap Draw(DoublePageSpec spec)
    {
        var bitmap = new SKBitmap(spec.Width, spec.Height);
        var random = new Random(spec.Seed);
        var book = Scale(spec.Book, spec.Width, spec.Height);
        var gutter = (float)(spec.GutterX * spec.Width);

        using (var canvas = new SKCanvas(bitmap))
        {
            canvas.Clear(spec.Background);
            DrawPaper(canvas, new SKRect(book.Left, book.Top, gutter, book.Bottom), spec.LeftPaper);
            DrawPaper(canvas, new SKRect(gutter, book.Top, book.Right, book.Bottom), spec.RightPaper);
            DrawShadow(canvas, spec, book, gutter);

            if (spec.HasText)
            {
                var inner = (float)(spec.InnerMargin * spec.Width);
                var outer = 0.05f * spec.Width;
                DrawText(canvas, random, new SKRect(book.Left + outer, book.Top + 60, gutter - inner, book.Bottom - 60));
                DrawText(canvas, random, new SKRect(gutter + inner, book.Top + 60, book.Right - outer, book.Bottom - 60));
            }
        }

        AddNoise(bitmap, spec.Noise, random);

        return bitmap;
    }

    /// <summary>
    /// Writes the photo as a JPEG. With an EXIF orientation the stored pixels are turned so that a viewer
    /// applying the orientation sees the upright photo.
    /// </summary>
    public static string WriteJpeg(string directory, DoublePageSpec spec, ushort? exifOrientation = null)
    {
        using var upright = Draw(spec);

        if (exifOrientation is null)
        {
            return TestImages.WriteJpeg(directory, upright);
        }

        using var stored = ToStored(upright, exifOrientation.Value);

        return TestImages.WriteJpeg(directory, stored, exifOrientation);
    }

    private static SKRect Scale(SKRect fractions, int width, int height)
    {
        return new SKRect(fractions.Left * width, fractions.Top * height, fractions.Right * width, fractions.Bottom * height);
    }

    private static void DrawPaper(SKCanvas canvas, SKRect area, SKColor color)
    {
        using var paint = new SKPaint { Color = color };
        canvas.DrawRect(area, paint);
    }

    private static void DrawShadow(SKCanvas canvas, DoublePageSpec spec, SKRect book, float gutter)
    {
        var halfWidth = (float)(spec.ShadowHalfWidth * spec.Width);

        if (spec.ShadowDepth <= 0 || halfWidth < 1)
        {
            return;
        }

        using var paint = new SKPaint();

        for (var offset = -halfWidth; offset <= halfWidth; offset++)
        {
            var falloff = 1 - (Math.Abs(offset) / halfWidth);
            var darkening = spec.ShadowDepth * falloff * falloff;
            paint.Color = new SKColor(0, 0, 0, (byte)Math.Clamp(darkening, 0, 255));
            canvas.DrawRect(gutter + offset, book.Top, 1, book.Height, paint);
        }
    }

    private static void DrawText(SKCanvas canvas, Random random, SKRect area)
    {
        using var ink = new SKPaint { Color = new SKColor(35, 32, 30) };

        for (var y = area.Top; y + LineHeight <= area.Bottom; y += LineSpacing)
        {
            var lineEnd = random.Next(8) == 0 ? area.Left + (area.Width * 0.5f) : area.Right;
            var x = area.Left;

            while (x < lineEnd)
            {
                var wordWidth = Math.Min(random.Next(14, 70), lineEnd - x);
                canvas.DrawRect(x, y, wordWidth, LineHeight, ink);
                x += wordWidth + WordGap;
            }
        }
    }

    private static void AddNoise(SKBitmap bitmap, int amplitude, Random random)
    {
        if (amplitude <= 0)
        {
            return;
        }

        var pixels = bitmap.Pixels;

        for (var index = 0; index < pixels.Length; index++)
        {
            var delta = random.Next(-amplitude, amplitude + 1);
            var pixel = pixels[index];
            pixels[index] = new SKColor(Shift(pixel.Red, delta), Shift(pixel.Green, delta), Shift(pixel.Blue, delta));
        }

        bitmap.Pixels = pixels;
    }

    private static byte Shift(byte value, int delta)
    {
        return (byte)Math.Clamp(value + delta, 0, 255);
    }

    /// <summary>Turns the upright photo into the stored pixels for EXIF orientation 6 or 8.</summary>
    private static SKBitmap ToStored(SKBitmap upright, ushort exifOrientation)
    {
        // Orientation 6 means "rotate 90° clockwise to view", so the stored image is turned the other way.
        var degrees = exifOrientation switch
        {
            6 => -90,
            8 => 90,
            _ => throw new ArgumentOutOfRangeException(nameof(exifOrientation), exifOrientation, "Only 6 and 8 are supported."),
        };

        var stored = new SKBitmap(upright.Height, upright.Width);
        using var canvas = new SKCanvas(stored);
        canvas.Translate(stored.Width / 2f, stored.Height / 2f);
        canvas.RotateDegrees(degrees);
        canvas.Translate(-upright.Width / 2f, -upright.Height / 2f);
        using var image = SKImage.FromBitmap(upright);
        canvas.DrawImage(image, 0, 0, new SKSamplingOptions(SKFilterMode.Nearest), paint: null);

        return stored;
    }
}
