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
    private const int PatternStep = 60;

    /// <summary>Text starts this far inside the paper, as a share of the paper's width.</summary>
    private const float TextInset = 0.1f;

    /// <summary>Draws the upright photo described by <paramref name="spec"/>. The caller disposes it.</summary>
    public static SKBitmap Draw(PageSpec spec)
    {
        var bitmap = new SKBitmap(spec.Width, spec.Height);
        var random = new Random(spec.Seed);
        var paper = PaperRect(spec);

        using (var canvas = new SKCanvas(bitmap))
        {
            DrawPage(canvas, spec, paper, random);
        }

        Shade(bitmap, spec.LeftLight);

        return bitmap;
    }

    /// <summary>The corners of the paper in the photo (top left, top right, bottom right, bottom left), in pixels.</summary>
    public static SKPoint[] PaperCorners(PageSpec spec)
    {
        ArgumentNullException.ThrowIfNull(spec);

        return Corners(spec, PaperRect(spec));
    }

    /// <summary>The corners of the block that holds the text, in pixels of the photo.</summary>
    public static SKPoint[] TextCorners(PageSpec spec)
    {
        ArgumentNullException.ThrowIfNull(spec);

        return Corners(spec, ContentRect(PaperRect(spec)));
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

        if (spec.PatternColor is { } pattern)
        {
            DrawPattern(canvas, spec, pattern);
        }

        // Skia turns clockwise for positive angles (y points down); lines rising to the right need the opposite.
        canvas.Translate(paper.MidX, paper.MidY);
        canvas.RotateDegrees((float)-spec.SkewDegrees);
        canvas.Translate(-paper.MidX, -paper.MidY);
        canvas.DrawRect(paper, paperPaint);

        var content = ContentRect(paper);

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

    private static SKRect PaperRect(PageSpec spec)
    {
        return new SKRect(
            spec.Paper.Left * spec.Width,
            spec.Paper.Top * spec.Height,
            spec.Paper.Right * spec.Width,
            spec.Paper.Bottom * spec.Height);
    }

    private static SKRect ContentRect(SKRect paper)
    {
        var margin = paper.Width * TextInset;

        return new SKRect(paper.Left + margin, paper.Top + margin, paper.Right - margin, paper.Bottom - margin);
    }

    /// <summary>The corners of <paramref name="rect"/> turned with the paper, as <see cref="DrawPage"/> turns it.</summary>
    private static SKPoint[] Corners(PageSpec spec, SKRect rect)
    {
        var paper = PaperRect(spec);
        var turn = SKMatrix.CreateRotationDegrees((float)-spec.SkewDegrees, paper.MidX, paper.MidY);

        return turn.MapPoints(
        [
            new SKPoint(rect.Left, rect.Top),
            new SKPoint(rect.Right, rect.Top),
            new SKPoint(rect.Right, rect.Bottom),
            new SKPoint(rect.Left, rect.Bottom),
        ]);
    }

    /// <summary>Squares and diagonal stripes, like a knitted blanket: dark and light edges in every direction.</summary>
    private static void DrawPattern(SKCanvas canvas, PageSpec spec, SKColor color)
    {
        using var paint = new SKPaint { Color = color, IsAntialias = true, StrokeWidth = 8 };

        for (var y = 0; y < spec.Height; y += PatternStep)
        {
            for (var x = (y / PatternStep % 2) * (PatternStep / 2); x < spec.Width; x += PatternStep)
            {
                canvas.DrawRect(x, y, PatternStep / 3f, PatternStep / 3f, paint);
            }
        }

        for (var start = -spec.Height; start < spec.Width; start += PatternStep * 2)
        {
            canvas.DrawLine(start, 0, start + spec.Height, spec.Height, paint);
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
