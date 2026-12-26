using Bindery.Core.Text;
using Bindery.Text.PostProcessing;

namespace Bindery.Text.Tests.PostProcessing;

public sealed class PageNumberRuleTests
{
    private readonly PageNumberRule _rule = new();

    [Fact]
    public void Apply_RemovesTheNumberAtTheBottom()
    {
        var page = Draft(Lines.Full("The boat drifted slowly towards the shore"), Lines.Short("and stopped.", block: 0), Lines.Centred("38", block: 1));

        var removed = _rule.Apply([page]);

        Assert.Equal(["The boat drifted slowly towards the shore", "and stopped."], Texts(page));
        var line = Assert.Single(removed);
        Assert.Equal(new RemovedLine(page.PageId, "38", RemovedLineReason.PageNumber), line);
    }

    [Fact]
    public void Apply_RemovesTheNumberAtTheTop()
    {
        var page = Draft(Lines.Centred("I09"), Lines.Full("The boat drifted slowly towards the shore", block: 1));

        _rule.Apply([page]);

        Assert.Equal(["The boat drifted slowly towards the shore"], Texts(page));
    }

    [Fact]
    public void Apply_KeepsALargeChapterNumber()
    {
        var page = Draft(Lines.Centred("3", height: 3), Lines.Full("The boat drifted slowly towards the shore", block: 1));

        var removed = _rule.Apply([page]);

        Assert.Empty(removed);
        Assert.Equal(2, page.Lines.Count);
    }

    [Fact]
    public void Apply_KeepsANumberInsideThePage()
    {
        var page = Draft(Lines.Full("The list had three parts"), Lines.Centred("2", block: 1), Lines.Full("and the second began here", block: 2));

        Assert.Empty(_rule.Apply([page]));
    }

    [Fact]
    public void Apply_KeepsALastLineThatIsText()
    {
        var page = Draft(Lines.Full("The boat drifted slowly towards the shore"), Lines.Short("12 men waited."));

        Assert.Empty(_rule.Apply([page]));
    }

    [Fact]
    public void Apply_RemovesTheNumberOfATextWithoutPositions()
    {
        var page = Draft(Lines.Plain("The boat drifted slowly towards the shore"), Lines.Plain("– 7 –", block: 1));

        _rule.Apply([page]);

        Assert.Equal(["The boat drifted slowly towards the shore"], Texts(page));
    }

    [Fact]
    public void Apply_LeavesABlankPageAlone()
    {
        Assert.Empty(_rule.Apply([Draft()]));
    }

    private static PageDraft Draft(params TextLine[] lines)
    {
        return new PageDraft(Guid.CreateVersion7(), lines);
    }

    private static List<string> Texts(PageDraft page)
    {
        return [.. page.Lines.Select(line => line.Text)];
    }
}
