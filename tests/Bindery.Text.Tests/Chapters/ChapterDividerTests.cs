using Bindery.Core.Models;
using Bindery.Core.Text;
using Bindery.Text.Chapters;

namespace Bindery.Text.Tests.Chapters;

public sealed class ChapterDividerTests
{
    private static readonly Guid _bookId = Guid.CreateVersion7();
    private static readonly Guid _pageOne = Guid.CreateVersion7();
    private static readonly Guid _pageTwo = Guid.CreateVersion7();
    private static readonly Guid _pageThree = Guid.CreateVersion7();
    private static readonly IReadOnlyList<Guid> _pageOrder = [_pageOne, _pageTwo, _pageThree];

    private readonly ChapterDivider _divider = new();

    [Fact]
    public void Divide_ReturnsNothingForAnEmptyBook()
    {
        Assert.Empty(_divider.Divide(BookText.Empty, _pageOrder, [Chapter(_pageOne, 0, "One")]));
    }

    [Fact]
    public void Divide_ReturnsTheWholeTextAsOneUntitledSectionWithoutChapters()
    {
        var text = Book((_pageOne, "a"), (_pageTwo, "b"));

        var section = Assert.Single(_divider.Divide(text, _pageOrder, []));

        Assert.Null(section.ChapterId);
        Assert.Null(section.Title);
        Assert.Equal(["a", "b"], Texts(section));
    }

    [Fact]
    public void Divide_PutsTheTextBeforeTheFirstChapterIntoAnUntitledSection()
    {
        var text = Book((_pageOne, "title page"), (_pageTwo, "Chapter 1"), (_pageTwo, "a"), (_pageThree, "Chapter 2"), (_pageThree, "b"));
        var first = Chapter(_pageTwo, 0, "One");
        var second = Chapter(_pageThree, 0, "Two");

        var sections = _divider.Divide(text, _pageOrder, [first, second]);

        Assert.Equal([null, first.Id, second.Id], sections.Select(section => section.ChapterId));
        Assert.Equal([null, "One", "Two"], sections.Select(section => section.Title));
        Assert.Equal(["Chapter 1", "a"], Texts(sections[1]));
        Assert.Equal(["Chapter 2", "b"], Texts(sections[2]));
    }

    [Fact]
    public void Divide_StartsTwoChaptersOnOnePageAtTheirParagraphs()
    {
        var text = Book((_pageOne, "1"), (_pageOne, "a"), (_pageOne, "2"), (_pageOne, "b"));

        var sections = _divider.Divide(text, _pageOrder, [Chapter(_pageOne, 0, "One"), Chapter(_pageOne, 2, "Two")]);

        Assert.Equal([["1", "a"], ["2", "b"]], sections.Select(Texts));
    }

    [Fact]
    public void Divide_GivesEachSectionTheLevelOfItsChapter()
    {
        var text = Book((_pageOne, "front"), (_pageTwo, "Part One"), (_pageTwo, "Chapter 1"), (_pageThree, "text"));
        var part = Chapter(_pageTwo, 0, "Part One") with { Level = ChapterLevel.Part };

        var sections = _divider.Divide(text, _pageOrder, [part, Chapter(_pageTwo, 1, "Chapter 1")]);

        Assert.Equal(
            [ChapterLevel.Chapter, ChapterLevel.Part, ChapterLevel.Chapter],
            sections.Select(section => section.Level));
    }

    [Fact]
    public void Divide_StartsAtTheLastParagraphOfThePageWhenTheParagraphDoesNotExist()
    {
        var text = Book((_pageOne, "a"), (_pageOne, "b"), (_pageTwo, "c"));

        var sections = _divider.Divide(text, _pageOrder, [Chapter(_pageOne, 5, "One")]);

        Assert.Equal([["a"], ["b", "c"]], sections.Select(Texts));
    }

    [Fact]
    public void Divide_StartsAtTheNextParagraphWhenNoneBeginsOnThePage()
    {
        // The paragraph of page one runs on over all of page two.
        var text = Book((_pageOne, "a"), (_pageThree, "b"));

        var sections = _divider.Divide(text, _pageOrder, [Chapter(_pageTwo, 0, "Two")]);

        Assert.Equal([["a"], ["b"]], sections.Select(Texts));
    }

    [Fact]
    public void Divide_LeavesOutChaptersWithoutTextOrOnUnknownPages()
    {
        var text = Book((_pageOne, "a"), (_pageTwo, "b"));
        var kept = Chapter(_pageTwo, 0, "Two");

        var sections = _divider.Divide(text, _pageOrder, [kept, Chapter(_pageThree, 0, "Three"), Chapter(Guid.NewGuid(), 0, "Gone")]);

        Assert.Equal([null, kept.Id], sections.Select(section => section.ChapterId));
    }

    [Fact]
    public void Divide_KeepsTheFirstOfTwoChaptersThatStartAtTheSameParagraph()
    {
        var text = Book((_pageOne, "a"), (_pageOne, "b"));
        var first = Chapter(_pageOne, 1, "First");

        var sections = _divider.Divide(text, _pageOrder, [first, Chapter(_pageOne, 9, "Clamped onto the same")]);

        Assert.Equal([null, first.Id], sections.Select(section => section.ChapterId));
    }

    [Fact]
    public void Divide_DoesNotCountPicturesWithinAPageAsItsParagraphs()
    {
        var text = WithParagraphs((_pageOne, "1"), (_pageOne, "a"), Picture(_pageOne), (_pageOne, "2"), (_pageOne, "b"));

        var sections = _divider.Divide(text, _pageOrder, [Chapter(_pageOne, 0, "One"), Chapter(_pageOne, 2, "Two")]);

        Assert.Equal([["1", "a"], ["", "2", "b"]], sections.Select(Texts));
    }

    [Fact]
    public void Divide_OpensAChapterWithThePictureAboveItsHeading()
    {
        var text = WithParagraphs((_pageOne, "a"), Picture(_pageTwo), (_pageTwo, "2"), (_pageTwo, "b"));

        var sections = _divider.Divide(text, _pageOrder, [Chapter(_pageOne, 0, "One"), Chapter(_pageTwo, 0, "Two")]);

        Assert.Equal([["a"], ["", "2", "b"]], sections.Select(Texts));
    }

    [Fact]
    public void Divide_LeavesAPictureOfThePreviousPageInThePreviousChapter()
    {
        var text = WithParagraphs((_pageOne, "a"), Picture(_pageOne), (_pageTwo, "2"), (_pageTwo, "b"));

        var sections = _divider.Divide(text, _pageOrder, [Chapter(_pageOne, 0, "One"), Chapter(_pageTwo, 0, "Two")]);

        Assert.Equal([["a", ""], ["2", "b"]], sections.Select(Texts));
    }

    [Fact]
    public void Divide_HandlesAThousandPages()
    {
        var pages = Enumerable.Range(0, 1000).Select(_ => Guid.CreateVersion7()).ToList();
        var text = new BookText([.. pages.Select(page => new TextParagraph(page, "text", TextParagraphKind.Paragraph, true))], []);
        var chapters = pages.Where((_, index) => index % 20 == 0).Select(page => Chapter(page, 0, "Chapter")).ToList();

        var sections = _divider.Divide(text, pages, chapters);

        Assert.Equal(50, sections.Count);
        Assert.All(sections, section => Assert.Equal(20, section.Paragraphs.Count));
    }

    private static Chapter Chapter(Guid pageId, int paragraph, string title)
    {
        return new Chapter(Guid.CreateVersion7(), _bookId, title, pageId, paragraph, ChapterSource.User);
    }

    private static BookText Book(params (Guid PageId, string Text)[] paragraphs)
    {
        return new BookText([.. paragraphs.Select(paragraph => new TextParagraph(paragraph.PageId, paragraph.Text, TextParagraphKind.Paragraph))], []);
    }

    private static TextParagraph Picture(Guid pageId)
    {
        return new TextParagraph(pageId, string.Empty, TextParagraphKind.Illustration, PictureId: Guid.CreateVersion7());
    }

    private static BookText WithParagraphs(params object[] paragraphs)
    {
        return new BookText([.. paragraphs.Select(ToParagraph)], []);
    }

    private static TextParagraph ToParagraph(object paragraph)
    {
        return paragraph switch
        {
            TextParagraph picture => picture,
            (Guid pageId, string text) => new TextParagraph(pageId, text, TextParagraphKind.Paragraph),
            _ => throw new ArgumentException("Neither a paragraph nor a page and text.", nameof(paragraph)),
        };
    }

    private static string[] Texts(ChapterText section)
    {
        return [.. section.Paragraphs.Select(paragraph => paragraph.Text)];
    }
}
