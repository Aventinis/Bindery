using SkiaSharp;

namespace Bindery.Imaging.Tests.Infrastructure;

/// <summary>
/// Draws synthetic photos of a single page on a background, optionally turned. No real book content is used.
/// </summary>
internal static class PageImages
{
    private const int LineSpacing = 24;
    private const int LineHeight = 10;
    private const int WordGap = 10;

    /// <summary>Draws the upright photo described by <paramref name="spec"/>. The caller disposes it.</summary>
    public static SKBitmap Draw(PageSpec spec)
    {
        var bitmap = new SKBitmap(spec.Width, spec.Height);
        var random = new Random(spec.Seed);
        var paper = new SKRect(
            spec.Paper.Left * spec.Width,
            spec.Paper.Top * spec.Height,
            spec.Paper.Right * spec.Width,
            spec.Paper.Bottom * spec.Height);

        using (var canvas = new SKCanvas(bitmap))
        {
            DrawPage(canvas, spec, paper, random);
        }

        Shade(bitmap, spec.LeftLight);

        return bitmap;
    }

    public static string WriteJpeg(string directory, PageSpec spec)
    {
        using var bitmap = Draw(spec);

        return TestImages.WriteJpeg(directory, bitmap);
    }

    private static void DrawPage(SKCanvas canvas, PageSpec spec, SKRect paper, Random random)
    {
        using var paperPaint = new SKPaint { Color = spec.PaperColor, IsAntialias = true };
        using var ink = new SKPaint { Color = spec.InkColor, IsAntialias = true };

        canvas.Clear(spec.Background);

        // Skia turns clockwise for positive angles (y points down); lines rising to the right need the opposite.
        canvas.Translate(paper.MidX, paper.MidY);
        canvas.RotateDegrees((float)-spec.SkewDegrees);
        canvas.Translate(-paper.MidX, -paper.MidY);
        canvas.DrawRect(paper, paperPaint);

        var margin = paper.Width * 0.1f;
        var content = new SKRect(paper.Left + margin, paper.Top + margin, paper.Right - margin, paper.Bottom - margin);

        switch (spec.Content)
        {
            case PageContent.Text:
                DrawText(canvas, random, content, ink);
                break;
            case PageContent.Picture:
                DrawPicture(canvas, content, ink);
                break;
            case PageContent.Blank:
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(spec), spec.Content, "Unknown page content.");
        }
    }

    /// <summary>Darkens the photo towards its left edge, like light falling from the right.</summary>
    private static void Shade(SKBitmap bitmap, double leftLight)
    {
        if (leftLight >= 1)
        {
            return;
        }

        var pixels = bitmap.Pixels;

        for (var index = 0; index < pixels.Length; index++)
        {
            var x = index % bitmap.Width;
            var factor = leftLight + ((1 - leftLight) * x / (bitmap.Width - 1));
            var pixel = pixels[index];
            pixels[index] = new SKColor(Scale(pixel.Red, factor), Scale(pixel.Green, factor), Scale(pixel.Blue, factor));
        }

        bitmap.Pixels = pixels;
    }

    private static byte Scale(byte value, double factor)
    {
        return (byte)Math.Clamp(Math.Round(value * factor), 0, 255);
    }

    private static void DrawText(SKCanvas canvas, Random random, SKRect area, SKPaint ink)
    {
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

    private static void DrawPicture(SKCanvas canvas, SKRect area, SKPaint ink)
    {
        var radius = area.Width * 0.18f;
        canvas.DrawCircle(area.MidX, area.Top + (area.Height * 0.3f), radius, ink);
        canvas.DrawCircle(area.Left + radius, area.Top + (area.Height * 0.7f), radius * 0.8f, ink);
        canvas.DrawCircle(area.Right - radius, area.Top + (area.Height * 0.75f), radius * 0.6f, ink);
    }
}
