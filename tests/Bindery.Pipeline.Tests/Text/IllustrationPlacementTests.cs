using Bindery.Core.Text;
using Bindery.Pipeline.Text;

namespace Bindery.Pipeline.Tests.Text;

public sealed class IllustrationPlacementTests
{
    private static readonly Guid _pageOne = Guid.CreateVersion7();
    private static readonly Guid _pageTwo = Guid.CreateVersion7();
    private static readonly Guid _pageThree = Guid.CreateVersion7();
    private static readonly Guid _pageFour = Guid.CreateVersion7();

    [Fact]
    public void Insert_ReturnsTheTextUnchangedWithoutIllustrations()
    {
        var text = Book((_pageOne, "a"), (_pageTwo, "b"));

        Assert.Same(text, IllustrationPlacement.Insert(text, [_pageOne, _pageTwo], new HashSet<Guid>()));
    }

    [Fact]
    public void Insert_PutsAnIllustrationBetweenTheTextOfThePagesAroundIt()
    {
        var text = Book((_pageOne, "a"), (_pageThree, "b"));

        var placed = IllustrationPlacement.Insert(text, [_pageOne, _pageTwo, _pageThree], Pages(_pageTwo));

        Assert.Equal(["a", "[picture]", "b"], Describe(placed));
        Assert.Equal(_pageTwo, placed.Paragraphs[1].PageId);
        Assert.True(placed.Paragraphs[1].StartsPage);
    }

    [Fact]
    public void Insert_KeepsAParagraphThatRunsOnAcrossTheIllustrationWhole()
    {
        // The paragraph starting on page one ends on page three; the picture follows it.
        var text = Book((_pageOne, "a"), (_pageOne, "b continues on page three"), (_pageThree, "c"));

        var placed = IllustrationPlacement.Insert(text, [_pageOne, _pageTwo, _pageThree], Pages(_pageTwo));

        Assert.Equal(["a", "b continues on page three", "[picture]", "c"], Describe(placed));
    }

    [Fact]
    public void Insert_KeepsTheOrderOfIllustrationsOnConsecutivePages()
    {
        var text = Book((_pageOne, "a"), (_pageFour, "b"));

        var placed = IllustrationPlacement.Insert(text, [_pageOne, _pageTwo, _pageThree, _pageFour], Pages(_pageThree, _pageTwo));

        Assert.Equal([_pageTwo, _pageThree], placed.Paragraphs.Where(IsPicture).Select(paragraph => paragraph.PageId));
        Assert.Equal(["a", "[picture]", "[picture]", "b"], Describe(placed));
    }

    [Fact]
    public void Insert_PutsIllustrationsBeforeAndAfterAllTextAtTheStartAndTheEnd()
    {
        var text = Book((_pageTwo, "a"), (_pageThree, "b"));

        var placed = IllustrationPlacement.Insert(text, [_pageOne, _pageTwo, _pageThree, _pageFour], Pages(_pageOne, _pageFour));

        Assert.Equal(["[picture]", "a", "b", "[picture]"], Describe(placed));
    }

    [Fact]
    public void Insert_PlacesIllustrationsOfABookWithoutText()
    {
        var placed = IllustrationPlacement.Insert(BookText.Empty, [_pageOne, _pageTwo], Pages(_pageOne, _pageTwo));

        Assert.Equal(["[picture]", "[picture]"], Describe(placed));
    }

    [Fact]
    public void Insert_LeavesOutIllustrationsOnPagesOutsideTheBookAndKeepsTheRemovedLines()
    {
        var removed = new RemovedLine(_pageOne, "12", RemovedLineReason.PageNumber);
        var text = new BookText([Paragraph(_pageOne, "a")], [removed]);

        var placed = IllustrationPlacement.Insert(text, [_pageOne], Pages(_pageTwo));

        Assert.Equal(["a"], Describe(placed));
        Assert.Equal([removed], placed.RemovedLines);
    }

    [Fact]
    public void Insert_HandlesAThousandPages()
    {
        var order = Enumerable.Range(0, 1000).Select(_ => Guid.CreateVersion7()).ToList();
        var text = new BookText([.. order.Where((_, index) => index % 10 != 0).Select(page => Paragraph(page, "text"))], []);

        var placed = IllustrationPlacement.Insert(text, order, order.Where((_, index) => index % 10 == 0).ToHashSet());

        Assert.Equal(1000, placed.Paragraphs.Count);
        Assert.Equal(order, placed.Paragraphs.Select(paragraph => paragraph.PageId));
    }

    private static bool IsPicture(TextParagraph paragraph)
    {
        return paragraph.Kind == TextParagraphKind.Illustration;
    }

    private static string[] Describe(BookText text)
    {
        return [.. text.Paragraphs.Select(paragraph => IsPicture(paragraph) ? "[picture]" : paragraph.Text)];
    }

    private static HashSet<Guid> Pages(params Guid[] pages)
    {
        return [.. pages];
    }

    private static BookText Book(params (Guid PageId, string Text)[] paragraphs)
    {
        return new BookText([.. paragraphs.Select(paragraph => Paragraph(paragraph.PageId, paragraph.Text))], []);
    }

    private static TextParagraph Paragraph(Guid pageId, string text)
    {
        return new TextParagraph(pageId, text, TextParagraphKind.Paragraph);
    }
}
