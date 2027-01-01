using Bindery.Core.Ocr;
using Bindery.Imaging.Analysis;
using SkiaSharp;

namespace Bindery.Imaging.Tests.Infrastructure;

/// <summary>
/// Draws a synthetic prepared page – 800 × 1200 px, a column from x = 100 to x = 700, lines 24 px high and 36 px
/// apart – with hatched pictures, and the recognized layout that goes with it. No real book content is used.
/// </summary>
internal sealed class PicturePageBuilder
{
    public const int Width = 800;
    public const int Height = 1200;
    public const int LineHeight = 24;
    public const int LinePitch = 36;
    public const int ColumnLeft = 100;
    public const int ColumnRight = 700;

    private readonly List<OcrLine> _lines = [];
    private readonly List<Action<SKCanvas>> _drawings = [];
    private bool _isDark;

    /// <summary>Lines of running text from <paramref name="top"/> as long as they end above <paramref name="bottom"/>.</summary>
    public PicturePageBuilder Text(int top, int bottom)
    {
        for (var y = top; y + LineHeight <= bottom; y += LinePitch)
        {
            AddLine(ColumnLeft, y, ColumnRight, words: 6);
        }

        return this;
    }

    /// <summary>A short label of one word, such as a place on a map.</summary>
    public PicturePageBuilder Label(int left, int top, int width)
    {
        AddLine(left, top, left + width, words: 1);

        return this;
    }

    /// <summary>A hatched picture, like an engraving, over <paramref name="area"/>.</summary>
    public PicturePageBuilder Picture(SKRect area)
    {
        _drawings.Add(canvas => Hatch(canvas, area));

        return this;
    }

    /// <summary>A dark shadow that grows darker towards the edge, like the fold of a thick book.</summary>
    public PicturePageBuilder Shadow(SKRect area)
    {
        _drawings.Add(canvas => Gradient(canvas, area));

        return this;
    }

    /// <summary>A page photographed in the dark: nearly black, every pixel a little brighter or darker.</summary>
    public PicturePageBuilder InTheDark()
    {
        _isDark = true;

        return this;
    }

    public (LuminanceImage Image, OcrResult Layout) Build()
    {
        using var bitmap = new SKBitmap(Width, Height, SKColorType.Rgba8888, SKAlphaType.Premul);

        if (_isDark)
        {
            bitmap.Pixels = Noise();
        }

        using (var canvas = new SKCanvas(bitmap))
        {
            if (!_isDark)
            {
                canvas.Clear(new SKColor(235, 230, 220));
            }

            foreach (var drawing in _drawings)
            {
                drawing(canvas);
            }
        }

        var layout = new OcrResult(Width, Height, [new OcrBlock(new OcrBoundingBox(0, 0, Width, Height), [.. _lines])]);

        return (LuminanceImage.FromBitmap(bitmap), layout);
    }

    private void AddLine(int left, int top, int right, int words)
    {
        var width = (right - left) / words;
        var lineWords = Enumerable.Range(0, words)
            .Select(index => new OcrWord("word", new OcrBoundingBox(left + (index * width), top, width - 8, LineHeight), 0.9))
            .ToList();
        var text = string.Join(' ', lineWords.Select(word => word.Text));

        _lines.Add(new OcrLine(text, new OcrBoundingBox(left, top, right - left, LineHeight), 0.9, lineWords));
        _drawings.Add(canvas => Letters(canvas, lineWords));
    }

    /// <summary>Thin upright strokes in each word's box, like letters.</summary>
    private static void Letters(SKCanvas canvas, IEnumerable<OcrWord> words)
    {
        using var paint = new SKPaint { Color = SKColors.Black, StrokeWidth = 2 };

        foreach (var word in words)
        {
            for (var x = word.Bounds.Left; x < word.Bounds.Right; x += 6)
            {
                canvas.DrawLine(x, word.Bounds.Top + 4, x, word.Bounds.Bottom, paint);
            }
        }
    }

    private static void Hatch(SKCanvas canvas, SKRect area)
    {
        using var paint = new SKPaint { Color = new SKColor(30, 30, 30), StrokeWidth = 1 };

        for (var y = area.Top; y < area.Bottom; y += 4)
        {
            canvas.DrawLine(area.Left, y, area.Right, y, paint);
        }
    }

    /// <summary>Sensor noise of a photo taken in the dark: every pixel between 2 and 12 of 255.</summary>
    private static SKColor[] Noise()
    {
        var random = new Random(7);
        var pixels = new SKColor[Width * Height];

        for (var index = 0; index < pixels.Length; index++)
        {
            var level = (byte)random.Next(2, 13);
            pixels[index] = new SKColor(level, level, level);
        }

        return pixels;
    }

    private static void Gradient(SKCanvas canvas, SKRect area)
    {
        using var shader = SKShader.CreateLinearGradient(
            new SKPoint(area.Left, 0),
            new SKPoint(area.Right, 0),
            [new SKColor(200, 195, 185), new SKColor(20, 20, 20)],
            SKShaderTileMode.Clamp);
        using var paint = new SKPaint { Shader = shader };

        canvas.DrawRect(area, paint);
    }
}
