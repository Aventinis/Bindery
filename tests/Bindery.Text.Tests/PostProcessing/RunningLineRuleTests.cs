using Bindery.Core.Text;
using Bindery.Text.PostProcessing;

namespace Bindery.Text.Tests.PostProcessing;

public sealed class RunningLineRuleTests
{
    private readonly RunningLineRule _headers = new(PageEdge.Top);
    private readonly RunningLineRule _footers = new(PageEdge.Bottom);

    [Fact]
    public void Apply_RemovesAHeaderRecurringOnThreePages()
    {
        var pages = Enumerable.Range(0, 3).Select(_ => Draft(Header("THE SILVER LAKE"), Body())).ToList();

        var removed = _headers.Apply(pages);

        Assert.Equal(3, removed.Count);
        Assert.All(removed, line => Assert.Equal(RemovedLineReason.RunningHeader, line.Reason));
        Assert.All(pages, page => Assert.Equal("The boat drifted slowly towards the shore", page.Lines[0].Text));
    }

    [Fact]
    public void Apply_ToleratesRecognitionErrorsInTheHeader()
    {
        var pages = new List<PageDraft>
        {
            Draft(Header("THE SILVER LAKE"), Body()),
            Draft(Header("THE SILVCR LAKE"), Body()),
            Draft(Header("TIIE SILVER LAKE"), Body()),
        };

        Assert.Equal(3, _headers.Apply(pages).Count);
    }

    [Fact]
    public void Apply_RemovesAlternatingBookAndChapterTitles()
    {
        var pages = Enumerable.Range(0, 6)
            .Select(index => Draft(Header(index % 2 == 0 ? "A JOURNEY NORTH" : "THE SILVER LAKE"), Body()))
            .ToList();

        Assert.Equal(6, _headers.Apply(pages).Count);
    }

    [Fact]
    public void Apply_RemovesAHeaderWithThePageNumberBesideIt()
    {
        var pages = new List<PageDraft>
        {
            Draft(Header("24 THE SILVER LAKE"), Body()),
            Draft(Header("THE SILVER LAKE 25"), Body()),
            Draft(Header("26 THE SILVER LAKE"), Body()),
        };

        Assert.Equal(3, _headers.Apply(pages).Count);
    }

    [Fact]
    public void Apply_RemovesAHeaderOnTwoPagesIfItIsSetApart()
    {
        var pages = new List<PageDraft> { Draft(Header("THE SILVER LAKE"), Body()), Draft(Header("THE SILVER LAKE"), Body()) };

        Assert.Equal(2, _headers.Apply(pages).Count);
    }

    [Fact]
    public void Apply_KeepsAShortLineThatTwoPagesHappenToStartWith()
    {
        // Two pages that start with the same short line of dialogue, flush left and without a gap.
        var pages = new List<PageDraft>
        {
            Draft(Lines.Short("‘No,’ said Ellen."), Body()),
            Draft(Lines.Short("‘No,’ said Ellen."), Body()),
        };

        Assert.Empty(_headers.Apply(pages));
    }

    [Fact]
    public void Apply_KeepsTheChapterTitleOnTheChaptersFirstPage()
    {
        // The chapter's first page starts with the chapter number; its title below matches the later headers.
        var pages = new List<PageDraft>
        {
            Draft(Lines.Centred("CHAPTER TEN", height: 1.5), Lines.Centred("The Silver Lake", height: 2), Body()),
            Draft(Header("THE SILVER LAKE"), Body()),
            Draft(Header("THE SILVER LAKE"), Body()),
            Draft(Header("THE SILVER LAKE"), Body()),
        };

        _headers.Apply(pages);

        Assert.Equal(["CHAPTER TEN", "The Silver Lake"], pages[0].Lines.Take(2).Select(line => line.Text));
    }

    [Fact]
    public void Apply_KeepsChapterNumbersOfShortChapters()
    {
        var pages = new List<PageDraft>
        {
            Draft(Lines.Centred("CHAPTER ONE", height: 1.5), Body()),
            Draft(Body(), Body()),
            Draft(Lines.Centred("CHAPTER TWO", height: 1.5), Body()),
            Draft(Body(), Body()),
            Draft(Lines.Centred("CHAPTER SIX", height: 1.5), Body()),
        };

        Assert.Empty(_headers.Apply(pages));
    }

    [Fact]
    public void Apply_KeepsHeadersThatRecurOnlyFarApart()
    {
        var pages = new List<PageDraft> { Draft(Lines.Short("‘No,’ said Ellen."), Body()) };
        pages.AddRange(Enumerable.Range(0, 5).Select(_ => Draft(Body(), Body())));
        pages.Add(Draft(Lines.Short("‘No,’ said Ellen."), Body()));
        pages.AddRange(Enumerable.Range(0, 5).Select(_ => Draft(Body(), Body())));
        pages.Add(Draft(Lines.Short("‘No,’ said Ellen."), Body()));

        Assert.Empty(_headers.Apply(pages));
    }

    [Fact]
    public void Apply_KeepsFullLinesOfRunningText()
    {
        var pages = Enumerable.Range(0, 4).Select(_ => Draft(Body(), Body())).ToList();

        Assert.Empty(_headers.Apply(pages));
        Assert.Empty(_footers.Apply(pages));
    }

    [Fact]
    public void Apply_KeepsTheOnlyLineOfAPage()
    {
        var pages = Enumerable.Range(0, 3).Select(_ => Draft(Header("THE SILVER LAKE"))).ToList();

        Assert.Empty(_headers.Apply(pages));
    }

    [Fact]
    public void Apply_RemovesFootersAtTheBottom()
    {
        var pages = Enumerable.Range(0, 3).Select(_ => Draft(Body(), Lines.Centred("A Journey North", gapBefore: 1.2))).ToList();

        var removed = _footers.Apply(pages);

        Assert.Equal(3, removed.Count);
        Assert.All(removed, line => Assert.Equal(RemovedLineReason.RunningFooter, line.Reason));
        Assert.Empty(_headers.Apply(pages));
    }

    [Fact]
    public void Apply_RemovesHeadersOfTextWithoutPositionsOnThreePages()
    {
        var pages = Enumerable.Range(0, 3)
            .Select(_ => Draft(Lines.Plain("THE SILVER LAKE"), Lines.Plain("The boat drifted slowly towards the shore")))
            .ToList();

        Assert.Equal(3, _headers.Apply(pages).Count);
    }

    [Fact]
    public void Apply_KeepsSentencesOfTextWithoutPositions()
    {
        var pages = Enumerable.Range(0, 3)
            .Select(_ => Draft(Lines.Plain("She nodded."), Lines.Plain("The boat drifted slowly towards the shore")))
            .ToList();

        Assert.Empty(_headers.Apply(pages));
    }

    [Fact]
    public void Apply_RemovesHeadersOfAThousandPagesQuickly()
    {
        var pages = Enumerable.Range(0, 1000)
            .Select(index => Draft(Header(index % 2 == 0 ? "A JOURNEY NORTH" : "CHAPTER TITLE " + (char)('A' + (index / 20 % 26))), Body()))
            .ToList();

        var removed = _headers.Apply(pages);

        Assert.Equal(1000, removed.Count);
    }

    private static TextLine Header(string text)
    {
        return Lines.Centred(text);
    }

    private static TextLine Body()
    {
        return Lines.Full("The boat drifted slowly towards the shore");
    }

    private static PageDraft Draft(params TextLine[] lines)
    {
        return new PageDraft(Guid.CreateVersion7(), lines);
    }
}
