using Bindery.Core.Ocr;
using Bindery.Text.ReadingOrder;

namespace Bindery.Text.Tests.ReadingOrder;

/// <summary>
/// Synthetic layouts: lines are 20 px high and 30 px apart, like body text in a prepared page.
/// </summary>
public sealed class ReadingOrderArrangerTests
{
    private const int LineHeight = 20;
    private const int LinePitch = 30;

    private readonly ReadingOrderArranger _arranger = new();

    [Fact]
    public void Arrange_ReadsAColumnTopToBottomWhateverTheBlockOrder()
    {
        var result = Page(
            Block(Line("third line", 40, Row(2), 500)),
            Block(Line("first line", 40, Row(0), 500), Line("second line", 40, Row(1), 500)),
            Block(Line("fourth line", 40, Row(3), 300)));

        Assert.Equal("first line\nsecond line\nthird line\nfourth line", _arranger.Arrange(result));
    }

    [Fact]
    public void Arrange_JoinsThePiecesOfACurvedLine()
    {
        // At the curled gutter the start of each line rises and comes as a block of its own.
        var result = Page(
            Block(Line("of the first line", 160, Row(0), 380), Line("of the second line", 160, Row(1), 380)),
            Block(Line("Start", 40, Row(0) - 7, 110), Line("Begin", 40, Row(1) - 7, 110)));

        Assert.Equal("Start of the first line\nBegin of the second line", _arranger.Arrange(result));
    }

    [Fact]
    public void Arrange_JoinsAStronglyCurvedLineByTheEndsOfItsPieces()
    {
        // The start of each line bends down towards the gutter: its rectangle reaches into the next line, but
        // its last word lies level with the rest of the line.
        var result = Page(
            Block(Curved("Start", Row(0)), Curved("Begin", Row(1)), Curved("Third", Row(2))),
            Block(
                Line("of the first line", 200, Row(0), 340),
                Line("of the second line", 200, Row(1), 340),
                Line("of the third line", 200, Row(2), 340)));

        Assert.Equal("Start of the first line\nBegin of the second line\nThird of the third line", _arranger.Arrange(result));
    }

    [Fact]
    public void Arrange_JoinsTheSplitPiecesOfABentLineThatRepeatTheWordAtTheSplit()
    {
        // The engine split the line where it rises towards the gutter and read the word at the split in both pieces.
        var result = Page(
            Block(Line("a first line", 40, Row(0), 330), Words(("the", 40, Row(1), 60), ("old", 110, Row(1), 50), ("harbour", 170, Row(1), 60))),
            Block(Words(("harbour", 176, Row(1) + 1, 60), ("town", 250, Row(1) - 4, 50), ("slept", 310, Row(1) - 9, 60))),
            Block(Line("a last line", 40, Row(2), 330)));

        Assert.Equal("a first line\nthe old harbour town slept\na last line", _arranger.Arrange(result));
    }

    [Fact]
    public void Arrange_UntanglesAParagraphSplitIntoFragments()
    {
        // The engine split the first lines into half-line blocks and reported them out of order.
        var result = Page(
            Block(Line("line two end", 300, Row(1), 240)),
            Block(Line("line one start", 40, Row(0), 240), Line("line two start", 40, Row(1), 240)),
            Block(Line("line one end", 300, Row(0) + 4, 240)),
            Block(Line("line three", 40, Row(2), 500)));

        Assert.Equal("line one start line one end\nline two start line two end\nline three", _arranger.Arrange(result));
    }

    [Fact]
    public void Arrange_ReadsTwoColumnsOneAfterTheOther()
    {
        var result = Page(
            Block(Line("left one", 40, Row(0), 300), Line("right one", 400, Row(0), 300)),
            Block(Line("left two", 40, Row(1), 300), Line("right two", 400, Row(1), 300)),
            Block(Line("left three", 40, Row(2), 300), Line("right three", 400, Row(2), 300)));

        Assert.Equal("left one\nleft two\nleft three\n\nright one\nright two\nright three", _arranger.Arrange(result));
    }

    [Fact]
    public void Arrange_KeepsTheEntriesOfATableOfContentsOnTheirRows()
    {
        var result = Page(
            Block(Line("The First Chapter", 40, Row(0), 260), Line("The Second Chapter", 40, Row(1), 280)),
            Block(Line("7", 600, Row(0), 12), Line("23", 590, Row(1), 22)));

        Assert.Equal("The First Chapter 7\nThe Second Chapter 23", _arranger.Arrange(result));
    }

    [Fact]
    public void Arrange_PutsADropCapInFrontOfTheFirstLine()
    {
        var result = Page(
            Block(Line("hen the story began", 110, Row(0), 430), Line("it was raining", 110, Row(1), 430)),
            Block(Line("W", 40, Row(0), 60, height: 2 * LinePitch + LineHeight)),
            Block(Line("and the third line", 110, Row(2), 430), Line("starts below it", 40, Row(3), 500)));

        Assert.Equal("When the story began\nit was raining\nand the third line\nstarts below it", _arranger.Arrange(result));
    }

    [Fact]
    public void Arrange_PutsADropCapInFrontOfTheFirstLineThatTouchesIt()
    {
        // The rectangle of the line beside the drop cap reaches a few pixels into the drop cap's.
        var result = Page(
            Block(Line("hen the story began", 96, Row(0), 444), Line("it was raining", 96, Row(1), 444)),
            Block(Line("W", 40, Row(0), 60, height: 2 * LinePitch + LineHeight)),
            Block(Line("and the third line", 40, Row(2), 500)));

        Assert.Equal("When the story began\nit was raining\nand the third line", _arranger.Arrange(result));
    }

    [Fact]
    public void Arrange_SeparatesAHeadingAndAPageNumber()
    {
        var result = Page(
            Block(Line("Chapter One", 200, 40, 200, height: 36)),
            Block(Line("first line", 40, Row(0), 500), Line("second line", 40, Row(1), 500)),
            Block(Line("12", 280, Row(1) + 120, 24)));

        Assert.Equal("Chapter One\n\nfirst line\nsecond line\n\n12", _arranger.Arrange(result));
    }

    [Fact]
    public void Arrange_DoesNotMergeLinesWhoseBoxesTouch()
    {
        // Descenders of one line and ascenders of the next make the boxes overlap a little.
        var result = Page(Block(
            Line("upper line", 40, 100, 500, height: 26),
            Line("lower line", 40, 120, 500, height: 26)));

        Assert.Equal("upper line\nlower line", _arranger.Arrange(result));
    }

    [Fact]
    public void Arrange_ReturnsNothingForAPageWithoutText()
    {
        Assert.Equal(string.Empty, _arranger.Arrange(OcrResult.Empty(800, 1200)));
        Assert.Equal(string.Empty, _arranger.Arrange(Page(Block(Line("  ", 40, 100, 50)))));
    }

    [Fact]
    public void Arrange_KeepsASingleLine()
    {
        Assert.Equal("Only line", _arranger.Arrange(Page(Block(Line(" Only line ", 40, 100, 200)))));
    }

    /// <summary>A line start from x 40 to 180 whose first word sits 45 px lower than its last word at <paramref name="top"/>.</summary>
    private static OcrLine Curved(string text, int top)
    {
        var first = new OcrWord(text, new OcrBoundingBox(40, top + 45, 60, LineHeight), 0.9);
        var last = new OcrWord(text, new OcrBoundingBox(120, top, 60, LineHeight), 0.9);

        return new OcrLine(text, new OcrBoundingBox(40, top, 140, 45 + LineHeight), 0.9, [first, last]);
    }

    private static OcrLine Words(params (string Text, int Left, int Top, int Width)[] words)
    {
        var boxes = words.Select(word => new OcrWord(word.Text, new OcrBoundingBox(word.Left, word.Top, word.Width, LineHeight), 0.9)).ToList();
        var left = boxes.Min(word => word.Bounds.Left);
        var top = boxes.Min(word => word.Bounds.Top);
        var right = boxes.Max(word => word.Bounds.Right);
        var bottom = boxes.Max(word => word.Bounds.Bottom);
        var text = string.Join(' ', words.Select(word => word.Text));

        return new OcrLine(text, new OcrBoundingBox(left, top, right - left, bottom - top), 0.9, boxes);
    }

    private static int Row(int index)
    {
        return 200 + (index * LinePitch);
    }

    private static OcrResult Page(params OcrBlock[] blocks)
    {
        return new OcrResult(800, 1200, blocks);
    }

    private static OcrBlock Block(params OcrLine[] lines)
    {
        var left = lines.Min(line => line.Bounds.Left);
        var top = lines.Min(line => line.Bounds.Top);
        var right = lines.Max(line => line.Bounds.Right);
        var bottom = lines.Max(line => line.Bounds.Bottom);

        return new OcrBlock(new OcrBoundingBox(left, top, right - left, bottom - top), lines);
    }

    private static OcrLine Line(string text, int left, int top, int width, int height = LineHeight)
    {
        return new OcrLine(text, new OcrBoundingBox(left, top, width, height), 0.9, []);
    }
}
