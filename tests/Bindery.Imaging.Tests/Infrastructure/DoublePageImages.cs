using SkiaSharp;

namespace Bindery.Imaging.Tests.Infrastructure;

/// <summary>
/// Draws synthetic photos of an open book: background, two pages with lines of "words" (dark bars), a
/// shadowed fold or a thin crease, optional drawing, finger, tilt and noise. No real book content is used.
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
            canvas.RotateDegrees((float)spec.TiltDegrees, spec.Width / 2f, spec.Height / 2f);
            DrawPaper(canvas, new SKRect(book.Left, book.Top, gutter, book.Bottom), spec.LeftPaper);
            DrawPaper(canvas, new SKRect(gutter, book.Top, book.Right, book.Bottom), spec.RightPaper);
            DrawShadow(canvas, spec, book, gutter);
            DrawCrease(canvas, spec, book, gutter);
            DrawPages(canvas, random, spec, book, gutter);

            if (spec.HasDrawing)
            {
                DrawDrawing(canvas, random, spec, new SKRect(book.Left, book.Top, book.Right, book.MidY));
            }

            if (spec.HasFinger)
            {
                DrawFinger(canvas, book, gutter);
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

    private static void DrawCrease(SKCanvas canvas, DoublePageSpec spec, SKRect book, float gutter)
    {
        if (spec.CreaseDepth <= 0)
        {
            return;
        }

        using var paint = new SKPaint { Color = new SKColor(0, 0, 0, (byte)Math.Clamp(spec.CreaseDepth, 0, 255)) };
        canvas.DrawRect(gutter - (spec.CreaseWidth / 2f), book.Top, spec.CreaseWidth, book.Height, paint);
    }

    private static void DrawPages(SKCanvas canvas, Random random, DoublePageSpec spec, SKRect book, float gutter)
    {
        if (!spec.HasText)
        {
            return;
        }

        var leftInner = (float)(spec.InnerMargin * spec.Width);
        var rightInner = (float)((spec.RightInnerMargin ?? spec.InnerMargin) * spec.Width);
        var outer = 0.05f * spec.Width;

        if (!spec.LeftPageBlank)
        {
            DrawText(canvas, random, spec, new SKRect(book.Left + outer, book.Top + 60, gutter - leftInner, book.Bottom - 60));
        }

        DrawText(canvas, random, spec, new SKRect(gutter + rightInner, book.Top + 60, book.Right - outer, book.Bottom - 60));
    }

    private static void DrawText(SKCanvas canvas, Random random, DoublePageSpec spec, SKRect area)
    {
        using var ink = new SKPaint { Color = spec.Ink };
        var scale = (float)spec.TextScale;
        var lineHeight = Math.Max(1, LineHeight * scale);
        var lineSpacing = Math.Max(2, LineSpacing * scale);

        for (var y = area.Top; y + lineHeight <= area.Bottom; y += lineSpacing)
        {
            var lineEnd = random.Next(8) == 0 ? area.Left + (area.Width * 0.5f) : area.Right;
            var x = area.Left;

            while (x < lineEnd)
            {
                var wordWidth = Math.Min(random.Next(14, 70) * scale, lineEnd - x);
                canvas.DrawRect(x, y, wordWidth, lineHeight, ink);
                x += wordWidth + (WordGap * scale);
            }
        }
    }

    /// <summary>Wavy strokes across the area, like the hatching of a map or illustration.</summary>
    private static void DrawDrawing(SKCanvas canvas, Random random, DoublePageSpec spec, SKRect area)
    {
        using var pen = new SKPaint { Color = spec.Ink, Style = SKPaintStyle.Stroke, StrokeWidth = 2, IsAntialias = true };

        for (var stroke = 0; stroke < 40; stroke++)
        {
            var baseline = area.Top + (float)(random.NextDouble() * area.Height);
            var previous = new SKPoint(area.Left, baseline);

            for (var x = area.Left + 25; x < area.Right; x += 25)
            {
                var next = new SKPoint(x, baseline + (float)(random.NextDouble() * 24) - 12);
                canvas.DrawLine(previous, next, pen);
                previous = next;
            }
        }
    }

    /// <summary>A finger lying over the fold near the bottom of the book.</summary>
    private static void DrawFinger(SKCanvas canvas, SKRect book, float gutter)
    {
        using var skin = new SKPaint { Color = new SKColor(196, 140, 120), IsAntialias = true };
        var width = book.Width * 0.06f;
        canvas.DrawOval(new SKRect(gutter - width, book.Bottom - (book.Height * 0.3f), gutter + width, book.Bottom), skin);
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
    internal static SKBitmap ToStored(SKBitmap upright, ushort exifOrientation)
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
