using Bindery.Core.Ocr;
using Bindery.Core.Text;
using Bindery.Text.Contents;

namespace Bindery.Text.Tests.Contents;

/// <summary>Synthetic contents pages: 1000 × 1500 px, words 30 px high, rows 45 px apart. Titles are made up.</summary>
public sealed class ContentsReaderTests
{
    private const int LineHeight = 30;
    private const int Pitch = 45;

    private readonly ContentsReader _reader = new();

    [Fact]
    public void Read_ReadsTitlesAndPageNumbers()
    {
        var entries = Read(
            Line(Row(0), ("Contents", 400, 160)),
            Line(Row(2), ("The", 100, 60), ("Silver", 170, 110), ("Lake", 290, 90), ("7", 880, 25)),
            Line(Row(3), ("The", 100, 60), ("Storm", 170, 110), ("29", 870, 40)));

        Assert.Equal([new ContentsEntry("The Silver Lake", 7), new ContentsEntry("The Storm", 29)], entries);
    }

    [Fact]
    public void Read_LeavesOutDotLeaders()
    {
        var entries = Read(
            Line(Row(0), ("The", 100, 60), ("Silver", 170, 110), ("Lake", 290, 90), ("...............", 400, 440), ("7", 880, 25)),
            Line(Row(1), ("The", 100, 60), ("Storm.........", 170, 300), ("29", 870, 40)));

        Assert.Equal(["The Silver Lake", "The Storm"], entries.Select(entry => entry.Title));
    }

    [Fact]
    public void Read_TakesTheTitleBesideANumberOfItsOwnAndOrdersEntriesFromTopToBottom()
    {
        // The engine read the column of numbers as lines of their own, after the titles.
        var entries = Read(
            Line(Row(0), ("The", 100, 60), ("Silver", 170, 110), ("Lake", 290, 90)),
            Line(Row(1), ("The", 100, 60), ("Storm", 170, 110)),
            Line(Row(0) + 6, ("7", 880, 25)),
            Line(Row(1) + 6, ("l29", 860, 50)));

        Assert.Equal([new ContentsEntry("The Silver Lake", 7), new ContentsEntry("The Storm", 129)], entries);
    }

    [Fact]
    public void Read_LeavesOutRomanNumbersAndLinesWithoutATitle()
    {
        var entries = Read(
            Line(Row(0), ("Preface", 100, 150), ("vii", 870, 40)),
            Line(Row(1), ("—", 100, 30), ("12", 870, 40)),
            Line(Row(2), ("Epilogue", 100, 150), ("301", 860, 50)));

        Assert.Equal([new ContentsEntry("Epilogue", 301)], entries);
    }

    [Fact]
    public void Read_FindsNoEntriesInRunningText()
    {
        var entries = Read(Line(Row(0), ("It", 100, 40), ("happened", 150, 160), ("in", 320, 40), ("the", 370, 60), ("year", 440, 80), ("1984", 530, 90)));

        Assert.Empty(entries);
    }

    [Fact]
    public void Read_FindsNoEntriesOnABlankPage()
    {
        Assert.Empty(_reader.Read(OcrResult.Empty(1000, 1500)));
    }

    private IReadOnlyList<ContentsEntry> Read(params OcrLine[] lines)
    {
        return _reader.Read(new OcrResult(1000, 1500, [.. lines.Select(line => new OcrBlock(line.Bounds, [line]))]));
    }

    private static int Row(int index)
    {
        return 100 + (index * Pitch);
    }

    private static OcrLine Line(int top, params (string Text, int Left, int Width)[] words)
    {
        var ocrWords = words
            .Select(word => new OcrWord(word.Text, new OcrBoundingBox(word.Left, top, word.Width, LineHeight), 0.9))
            .ToList();
        var left = words.Min(word => word.Left);
        var right = words.Max(word => word.Left + word.Width);

        return new OcrLine(string.Join(' ', words.Select(word => word.Text)), new OcrBoundingBox(left, top, right - left, LineHeight), 0.9, ocrWords);
    }
}
