using Bindery.Core.Ocr;
using Bindery.Core.Text;
using Bindery.Text.WordCheck;

namespace Bindery.Text.Tests.WordCheck;

public sealed class PageWordExtractorTests
{
    private static readonly Guid _pageId = Guid.CreateVersion7();
    private static readonly OcrBoundingBox _box = new(0, 0, 10, 10);

    private readonly PageWordExtractor _extractor = new();

    [Fact]
    public void FromLayout_ReadsTheWordsWithTheirConfidenceWithoutPunctuation()
    {
        var layout = Layout(Block(Line(("„Anna,", 0.9), ("sagte", 0.5), ("er.", null))));

        var page = _extractor.FromLayout(_pageId, layout);

        Assert.Equal(_pageId, page.PageId);
        Assert.False(page.IsChecked);
        Assert.Equal(
            [new RecognizedWord("Anna", 0.9), new RecognizedWord("sagte", 0.5), new RecognizedWord("er", null)],
            page.Words);
    }

    [Fact]
    public void FromLayout_LeavesOutAWordBrokenAtTheLineEnd()
    {
        var layout = Layout(Block(Line(("ein", 0.9), ("Wort-", 0.9)), Line(("teil", 0.9), ("weiter", 0.9))));

        var page = _extractor.FromLayout(_pageId, layout);

        Assert.Equal(["ein", "weiter"], page.Words.Select(word => word.Text));
    }

    [Fact]
    public void FromLayout_LeavesOutAWordBrokenAtTheLineEndWithItsHyphenOnItsOwn()
    {
        var layout = Layout(Block(Line(("ein", 0.9), ("Wort", 0.9), ("-", 0.9)), Line(("teil", 0.9), ("weiter", 0.9))));

        var page = _extractor.FromLayout(_pageId, layout);

        Assert.Equal(["ein", "weiter"], page.Words.Select(word => word.Text));
    }

    [Fact]
    public void FromLayout_KeepsAWordBeforeADashThatIsNotAHyphen()
    {
        var layout = Layout(Block(Line(("ein", 0.9), ("Wort", 0.9), ("–", 0.9)), Line(("weiter", 0.9))));

        var page = _extractor.FromLayout(_pageId, layout);

        Assert.Equal(["ein", "Wort", "weiter"], page.Words.Select(word => word.Text));
    }

    [Fact]
    public void FromLayout_DoesNotCarryABrokenWordIntoTheNextBlock()
    {
        var layout = Layout(Block(Line(("Ende-", 0.9))), Block(Line(("Anfang", 0.9))));

        var page = _extractor.FromLayout(_pageId, layout);

        Assert.Equal(["Anfang"], page.Words.Select(word => word.Text));
    }

    [Fact]
    public void FromLayout_KeepsAHyphenatedCompoundInsideTheLine()
    {
        var layout = Layout(Block(Line(("Nord-Süd", 0.9), ("Achse", 0.9))));

        var page = _extractor.FromLayout(_pageId, layout);

        Assert.Equal(["Nord-Süd", "Achse"], page.Words.Select(word => word.Text));
    }

    [Fact]
    public void FromLayout_ClampsConfidences()
    {
        var page = _extractor.FromLayout(_pageId, Layout(Block(Line(("Wort", 1.5)))));

        Assert.Equal(1.0, Assert.Single(page.Words).Confidence);
    }

    [Fact]
    public void FromLayout_SkipsWordsThatAreOnlyPunctuation()
    {
        var page = _extractor.FromLayout(_pageId, Layout(Block(Line(("–", 0.9), ("…", 0.9)))));

        Assert.Empty(page.Words);
    }

    [Fact]
    public void FromLayout_ReadsNothingFromABlankPage()
    {
        Assert.Empty(_extractor.FromLayout(_pageId, OcrResult.Empty(100, 100)).Words);
    }

    [Fact]
    public void FromText_ReadsTheWordsOfTheLinesWithoutHeadingMarkers()
    {
        var page = _extractor.FromText(_pageId, "# Kapitel Eins\n\nDas Haus,\nder Garten.", isChecked: true);

        Assert.True(page.IsChecked);
        Assert.Equal(["Kapitel", "Eins", "Das", "Haus", "der", "Garten"], page.Words.Select(word => word.Text));
        Assert.All(page.Words, word => Assert.Null(word.Confidence));
    }

    [Fact]
    public void FromText_LeavesOutAWordBrokenAtTheLineEnd()
    {
        var page = _extractor.FromText(_pageId, "ein Wort-\nteil weiter", isChecked: false);

        Assert.Equal(["ein", "weiter"], page.Words.Select(word => word.Text));
    }

    [Fact]
    public void FromText_EndsABrokenWordAtABlankLine()
    {
        var page = _extractor.FromText(_pageId, "Ende-\n\nAnfang", isChecked: false);

        Assert.Equal(["Anfang"], page.Words.Select(word => word.Text));
    }

    [Fact]
    public void FromText_HandlesWindowsLineEndings()
    {
        var page = _extractor.FromText(_pageId, "Das Haus\r\nder Garten\r\n", isChecked: false);

        Assert.Equal(["Das", "Haus", "der", "Garten"], page.Words.Select(word => word.Text));
    }

    private static OcrResult Layout(params OcrBlock[] blocks)
    {
        return new OcrResult(100, 100, blocks);
    }

    private static OcrBlock Block(params OcrLine[] lines)
    {
        return new OcrBlock(_box, lines);
    }

    private static OcrLine Line(params (string Text, double? Confidence)[] words)
    {
        var ocrWords = words.Select(word => new OcrWord(word.Text, _box, word.Confidence)).ToList();

        return new OcrLine(string.Join(' ', words.Select(word => word.Text)), _box, null, ocrWords);
    }
}
