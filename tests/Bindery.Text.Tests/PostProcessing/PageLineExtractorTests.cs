using Bindery.Core.Ocr;
using Bindery.Text.PostProcessing;
using static Bindery.Text.Tests.PostProcessing.Layouts;

namespace Bindery.Text.Tests.PostProcessing;

/// <summary>Synthetic layouts (<see cref="Layouts"/>): the column runs from x = 100 to x = 700.</summary>
public sealed class PageLineExtractorTests
{
    private readonly PageLineExtractor _extractor = new();

    [Fact]
    public void FromLayout_MeasuresIndentAndShortLinesInLineHeights()
    {
        var result = Page(
            Line("The boat drifted slowly towards the", 130, 0, 700),
            Line("shore and stopped in the soft sand", 100, 1, 700),
            Line("at last.", 100, 2, 260),
            Line("Nobody on the beach saw it come", 130, 3, 700),
            Line("in until the keel scraped the sand", 100, 4, 700));

        var page = _extractor.FromLayout(Guid.CreateVersion7(), result);

        Assert.Equal(5, page.Lines.Count);
        Assert.All(page.Lines, line => Assert.Equal(0, line.Block));
        Assert.Equal(1.5, page.Lines[0].Metrics!.Indent, 1);
        Assert.Equal(0, page.Lines[1].Metrics!.Indent, 1);
        Assert.Equal(22, page.Lines[2].Metrics!.RightGap, 1);
        Assert.Equal(0, page.Lines[3].Metrics!.RightGap, 1);
        Assert.Equal(0.5, page.Lines[1].Metrics!.GapBefore, 1);
        Assert.Equal(0, page.Lines[0].Metrics!.GapBefore);
        Assert.All(page.Lines, line => Assert.Equal(1, line.Metrics!.Height, 1));
    }

    [Fact]
    public void FromLayout_MeasuresTheEdgesOfASlantedColumn()
    {
        // Taken at an angle: every line starts and ends 6 px further right than the one above.
        var lines = Enumerable.Range(0, 10)
            .Select(index => Line("line of running text " + index, 100 + (index * 6), index, 700 + (index * 6)))
            .ToArray();

        var page = _extractor.FromLayout(Guid.CreateVersion7(), Page(lines));

        Assert.All(page.Lines, line => Assert.InRange(line.Metrics!.Indent, -0.2, 0.2));
        Assert.All(page.Lines, line => Assert.InRange(line.Metrics!.RightGap, -0.2, 0.2));
    }

    [Fact]
    public void FromLayout_MeasuresAHeaderAgainstThePagesColumn()
    {
        var result = Page(
            Line("THE SILVER LAKE", 320, 0, 480),
            Line("The boat drifted slowly towards the", 100, 2, 700),
            Line("shore and stopped in the soft sand", 100, 3, 700),
            Line("where it lay all night until the", 100, 4, 700));

        var page = _extractor.FromLayout(Guid.CreateVersion7(), result);

        Assert.Equal([0, 1, 1, 1], page.Lines.Select(line => line.Block));
        var header = page.Lines[0].Metrics!;
        Assert.Equal(11, header.Indent, 1);
        Assert.Equal(11, header.RightGap, 1);
        Assert.Equal(0, header.CentreOffset, 1);
        Assert.Equal(2, page.Lines[1].Metrics!.GapBefore, 1);
    }

    [Fact]
    public void FromLayout_DoesNotIndentTheLinesBesideADropCap()
    {
        var dropCap = new OcrLine("S", new OcrBoundingBox(100, Top(0), 40, 50), null, [new OcrWord("S", new OcrBoundingBox(100, Top(0), 40, 50), null)]);
        var result = new OcrResult(800, 1200, [
            new OcrBlock(dropCap.Bounds, [dropCap]),
            new OcrBlock(new OcrBoundingBox(138, Top(0), 562, 200), [
                Line("ince the storm the boat had lain", 138, 0, 700),
                Line("on the shore, waiting for the tide", 138, 1, 700),
                Line("to lift it again from the soft", 100, 2, 700),
                Line("sand where it had come to rest", 100, 3, 700),
            ]),
        ]);

        var page = _extractor.FromLayout(Guid.CreateVersion7(), result);

        Assert.Equal("Since the storm the boat had lain", page.Lines[0].Text);
        Assert.All(page.Lines, line => Assert.InRange(line.Metrics!.Indent, -0.2, 0.2));
    }

    [Fact]
    public void FromLayout_ReturnsNoLinesForABlankPage()
    {
        Assert.Empty(_extractor.FromLayout(Guid.CreateVersion7(), OcrResult.Empty(800, 1200)).Lines);
    }

    [Fact]
    public void FromText_StartsABlockAtEveryBlankLine()
    {
        var pageId = Guid.CreateVersion7();

        var page = _extractor.FromText(pageId, "  THE SILVER LAKE \r\n\r\nThe boat drifted\nslowly.\n\n\n\nNobody saw it.\n");

        Assert.Equal(pageId, page.PageId);
        Assert.Equal(["THE SILVER LAKE", "The boat drifted", "slowly.", "Nobody saw it."], page.Lines.Select(line => line.Text));
        Assert.Equal([0, 1, 1, 2], page.Lines.Select(line => line.Block));
        Assert.All(page.Lines, line => Assert.Null(line.Metrics));
    }

    [Fact]
    public void FromText_ReadsLinesMarkedAsHeadings()
    {
        var page = _extractor.FromText(Guid.CreateVersion7(), "# Chapter Two\n#   The Storm \n\nThe boat # drifted.\n#\n#slowly");

        Assert.Equal(["Chapter Two", "The Storm", "The boat # drifted.", "#", "#slowly"], page.Lines.Select(line => line.Text));
        Assert.Equal([true, true, false, false, false], page.Lines.Select(line => line.IsHeading));
    }

    [Fact]
    public void FromText_ReturnsNoLinesForAnEmptyText()
    {
        Assert.Empty(_extractor.FromText(Guid.CreateVersion7(), "\n \n").Lines);
    }

    [Fact]
    public void FromText_MarksTheLinesAsReadFromText()
    {
        var page = _extractor.FromText(Guid.CreateVersion7(), "# Chapter Two\n\nThe boat drifted");

        Assert.All(page.Lines, line => Assert.True(line.IsFromText));
        Assert.All(_extractor.FromLayout(Guid.CreateVersion7(), Page(Line("The boat drifted", 100, 0, 700))).Lines, line => Assert.False(line.IsFromText));
    }

    [Fact]
    public void FromText_TakesTheMetricsOfTheRecognizedLinesItStillMatches()
    {
        var recognition = Page(
            Line("The boat drifted slowly towards the", 130, 0, 700),
            Line("shore and stopped in the soft sand", 100, 1, 700),
            Line("at lasl.", 100, 2, 260));
        var pageId = Guid.CreateVersion7();
        var recognized = _extractor.FromLayout(pageId, recognition).Lines;

        var page = _extractor.FromText(pageId, "The boat drifted slowly towards the\nshore, where it stopped for good\nat last.", recognition);

        Assert.Equal(recognized[0].Metrics, page.Lines[0].Metrics);
        Assert.Null(page.Lines[1].Metrics);
        Assert.Equal(recognized[2].Metrics, page.Lines[2].Metrics);
        Assert.Equal("at last.", page.Lines[2].Text);
        Assert.All(page.Lines, line => Assert.True(line.IsFromText));
    }
}
