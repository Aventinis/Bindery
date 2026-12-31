using Bindery.Core.Ocr;

namespace Bindery.Text.Tests.PostProcessing;

/// <summary>
/// Builds synthetic recognized layouts: an 800 × 1200 px page, words 20 px high, lines 30 px apart from y = 100.
/// The body column runs from x = 100 to x = 700. Texts are made up.
/// </summary>
internal static class Layouts
{
    public const int WordHeight = 20;
    public const int LinePitch = 30;

    public static OcrResult Page(params OcrBlock[] blocks)
    {
        return new OcrResult(800, 1200, blocks);
    }

    public static OcrResult Page(params OcrLine[] lines)
    {
        return Page(new OcrBlock(new OcrBoundingBox(0, 0, 800, 1200), lines));
    }

    /// <summary>The top of the line in the given row.</summary>
    public static int Top(int row)
    {
        return 100 + (row * LinePitch);
    }

    /// <summary>A line whose words fill it evenly.</summary>
    public static OcrLine Line(string text, int left, int row, int right)
    {
        var texts = text.Split(' ');
        var width = (double)(right - left) / texts.Length;
        var words = texts
            .Select((word, index) => new OcrWord(word, new OcrBoundingBox(left + (int)(index * width), Top(row), (int)width - 4, WordHeight), null))
            .ToList();

        return new OcrLine(text, new OcrBoundingBox(left, Top(row), right - left, WordHeight), null, words);
    }
}
