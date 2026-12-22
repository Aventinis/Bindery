using Bindery.Core.Ocr;

namespace Bindery.Core.Tests.Ocr;

public sealed class OcrResultTests
{
    private static readonly OcrBoundingBox _box = new(0, 0, 10, 10);

    [Fact]
    public void Text_JoinsLinesWithLineBreaksAndBlocksWithBlankLines()
    {
        var result = new OcrResult(100, 200,
        [
            Block(Line("CHAPTER ONE")),
            Block(Line("The binder opened"), Line("the first parcel")),
        ]);

        Assert.Equal("CHAPTER ONE\n\nThe binder opened\nthe first parcel", result.Text);
    }

    [Fact]
    public void Text_SkipsEmptyBlocks()
    {
        var result = new OcrResult(100, 200, [Block(), Block(Line("12"))]);

        Assert.Equal("12", result.Text);
    }

    [Fact]
    public void Empty_HasNoTextAndNoConfidence()
    {
        var result = OcrResult.Empty(100, 200);

        Assert.Equal(string.Empty, result.Text);
        Assert.Null(result.AverageWordConfidence);
        Assert.Equal((100, 200), (result.ImageWidth, result.ImageHeight));
    }

    [Fact]
    public void AverageWordConfidence_IgnoresWordsWithoutConfidence()
    {
        var line = new OcrLine("a b c", _box, null,
        [
            new OcrWord("a", _box, 0.5),
            new OcrWord("b", _box, null),
            new OcrWord("c", _box, 1.0),
        ]);

        var result = new OcrResult(10, 10, [new OcrBlock(_box, [line])]);

        Assert.Equal(0.75, result.AverageWordConfidence);
    }

    [Fact]
    public void BoundingBox_ComputesRightAndBottom()
    {
        var box = new OcrBoundingBox(10, 20, 30, 40);

        Assert.Equal((40, 60), (box.Right, box.Bottom));
    }

    [Fact]
    public void DefaultOptions_PreferGermanThenEnglish()
    {
        Assert.Equal(["deu", "eng"], OcrOptions.Default.Languages);
    }

    private static OcrBlock Block(params OcrLine[] lines) => new(_box, lines);

    private static OcrLine Line(string text) => new(text, _box, null, []);
}
