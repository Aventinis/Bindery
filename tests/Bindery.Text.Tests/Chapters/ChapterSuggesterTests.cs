using Bindery.Core.Models;
using Bindery.Core.Text;
using Bindery.Text.Chapters;

namespace Bindery.Text.Tests.Chapters;

public sealed class ChapterSuggesterTests
{
    private const string BookTitle = "The Silver Lake";

    private readonly ChapterSuggester _suggester = new();

    private static readonly Guid _pageOne = Guid.CreateVersion7();
    private static readonly Guid _pageTwo = Guid.CreateVersion7();
    private static readonly Guid _pageThree = Guid.CreateVersion7();

    [Fact]
    public void Suggest_ReturnsNothingForAnEmptyBook()
    {
        Assert.Empty(_suggester.Suggest(BookText.Empty, BookTitle));
    }

    [Fact]
    public void Suggest_FindsAChapterHeadingByItsWordingAnywhereOnAPage()
    {
        var text = Book(
            Body(_pageOne, "The boat drifted slowly towards the shore.", startsPage: true),
            Body(_pageOne, "Chapter 2"),
            Body(_pageOne, "Nobody on the beach saw it come in."));

        Assert.Equal([new ChapterSuggestion(_pageOne, 1, "Chapter 2")], _suggester.Suggest(text, BookTitle));
    }

    [Fact]
    public void Suggest_FindsAHeadingThatIsOnlyANumber()
    {
        var text = Book(
            Body(_pageOne, "The boat drifted slowly towards the shore.", startsPage: true),
            Heading(_pageOne, "II"),
            Body(_pageOne, "Nobody on the beach saw it come in."));

        Assert.Equal([new ChapterSuggestion(_pageOne, 1, "II")], _suggester.Suggest(text, BookTitle));
    }

    [Fact]
    public void Suggest_FindsAHeadingAtTheTopOfAPage()
    {
        var text = Book(
            Body(_pageOne, "The boat drifted slowly towards the shore.", startsPage: true),
            Heading(_pageTwo, "The Storm", startsPage: true),
            Body(_pageTwo, "Nobody on the beach saw it come in."));

        Assert.Equal([new ChapterSuggestion(_pageTwo, 0, "The Storm")], _suggester.Suggest(text, BookTitle));
    }

    [Fact]
    public void Suggest_IgnoresAHeadingInTheMiddleOfAPage()
    {
        // A centred line in the text – a quotation, a letter's signature or a poem – is no chapter.
        var text = Book(
            Body(_pageOne, "The boat drifted slowly towards the shore.", startsPage: true),
            Heading(_pageOne, "Yours sincerely, Anna"),
            Body(_pageOne, "Nobody on the beach saw it come in."));

        Assert.Empty(_suggester.Suggest(text, BookTitle));
    }

    [Fact]
    public void Suggest_JoinsTheHeadingsBelowTheChapterNumberIntoTheTitle()
    {
        var text = Book(
            Heading(_pageOne, "Chapter 3", startsPage: true),
            Heading(_pageOne, "The Storm"),
            Body(_pageOne, "Nobody on the beach saw it come in."),
            Heading(_pageTwo, "Kapitel 4:", startsPage: true),
            Heading(_pageTwo, "Die Reise"),
            Body(_pageTwo, "Anna packte ihre Sachen."));

        Assert.Equal(
            [new ChapterSuggestion(_pageOne, 0, "Chapter 3 – The Storm"), new ChapterSuggestion(_pageTwo, 0, "Kapitel 4: Die Reise")],
            _suggester.Suggest(text, BookTitle));
    }

    [Fact]
    public void Suggest_KeepsAPartAndItsFirstChapterApart()
    {
        var text = Book(
            Heading(_pageOne, "Part One", startsPage: true),
            Heading(_pageOne, "Chapter 1"),
            Body(_pageOne, "Nobody on the beach saw it come in."));

        Assert.Equal(
            [
                new ChapterSuggestion(_pageOne, 0, "Part One", ChapterLevel.Part),
                new ChapterSuggestion(_pageOne, 1, "Chapter 1", ChapterLevel.Chapter),
            ],
            _suggester.Suggest(text, BookTitle));
    }

    [Fact]
    public void Suggest_JoinsTheTitleOfAPartAndKeepsItAPart()
    {
        var text = Book(
            Heading(_pageOne, "Zweiter Teil", startsPage: true),
            Heading(_pageOne, "Die Rückkehr"),
            Body(_pageOne, "Anna kam im Winter zurück."),
            Heading(_pageTwo, "Kapitel 7", startsPage: true),
            Body(_pageTwo, "Der Schnee lag hoch."));

        Assert.Equal(
            [
                new ChapterSuggestion(_pageOne, 0, "Zweiter Teil – Die Rückkehr", ChapterLevel.Part),
                new ChapterSuggestion(_pageTwo, 0, "Kapitel 7", ChapterLevel.Chapter),
            ],
            _suggester.Suggest(text, BookTitle));
    }

    [Fact]
    public void Suggest_MakesHeadingsWithoutAPartWordChapters()
    {
        var text = Book(
            Heading(_pageOne, "Prologue", startsPage: true),
            Heading(_pageTwo, "XII", startsPage: true),
            Heading(_pageThree, "Act II", startsPage: true));

        Assert.All(_suggester.Suggest(text, BookTitle), suggestion => Assert.Equal(ChapterLevel.Chapter, suggestion.Level));
    }

    [Fact]
    public void Suggest_DoesNotJoinMoreThanTwoHeadingsOrHeadingsOfTheNextPage()
    {
        var text = Book(
            Heading(_pageOne, "Chapter 3", startsPage: true),
            Heading(_pageOne, "One"),
            Heading(_pageOne, "Two"),
            Heading(_pageOne, "Three"),
            Heading(_pageTwo, "4", startsPage: true));

        var suggestions = _suggester.Suggest(text, BookTitle);

        Assert.Equal("Chapter 3 – One – Two", suggestions[0].Title);
        Assert.Equal([_pageOne, _pageTwo], suggestions.Select(suggestion => suggestion.PageId));
    }

    [Fact]
    public void Suggest_IgnoresHeadingsThatRepeatTheBookTitle()
    {
        var text = Book(
            Heading(_pageOne, "THE SILVER LAKE", startsPage: true),
            Heading(_pageTwo, "The Storm", startsPage: true),
            Body(_pageTwo, "Nobody on the beach saw it come in."));

        Assert.Equal([new ChapterSuggestion(_pageTwo, 0, "The Storm")], _suggester.Suggest(text, BookTitle));
    }

    [Fact]
    public void Suggest_IgnoresSceneBreaks()
    {
        var text = Book(
            Body(_pageOne, "The boat drifted slowly towards the shore.", startsPage: true),
            Heading(_pageTwo, "* * *", startsPage: true),
            Body(_pageTwo, "Nobody on the beach saw it come in."));

        Assert.Empty(_suggester.Suggest(text, BookTitle));
    }

    [Fact]
    public void Suggest_IgnoresHeadingsThatStandAtTheTopOfSeveralPages()
    {
        // A running header the furniture rules kept is no chapter title.
        var text = Book(
            Heading(_pageOne, "Memories of Summer", startsPage: true),
            Body(_pageOne, "The boat drifted slowly towards the shore."),
            Heading(_pageTwo, "Memories of Sumner", startsPage: true),
            Body(_pageTwo, "Nobody on the beach saw it come in."),
            Heading(_pageThree, "Day 3", startsPage: true));

        Assert.Equal([new ChapterSuggestion(_pageThree, 0, "Day 3")], _suggester.Suggest(text, BookTitle));
    }

    [Fact]
    public void Suggest_KeepsTitlesThatDifferOnlyInTheirNumber()
    {
        var text = Book(
            Heading(_pageOne, "Day 1", startsPage: true),
            Heading(_pageTwo, "Day 2", startsPage: true));

        Assert.Equal(2, _suggester.Suggest(text, BookTitle).Count);
    }

    [Fact]
    public void Suggest_IgnoresALongHeadingAtTheTopOfAPage()
    {
        var text = Book(Heading(_pageOne, new string('a', ChapterSuggester.MaxTitleLength + 1), startsPage: true));

        Assert.Empty(_suggester.Suggest(text, BookTitle));
    }

    [Fact]
    public void Suggest_CountsTheParagraphOnItsPage()
    {
        var text = Book(
            Body(_pageOne, "The boat drifted slowly towards the shore.", startsPage: true),
            Body(_pageTwo, "and nobody saw it."),
            Body(_pageTwo, "Anna waited."),
            Body(_pageTwo, "Kapitel 5"));

        Assert.Equal([new ChapterSuggestion(_pageTwo, 2, "Kapitel 5")], _suggester.Suggest(text, BookTitle));
    }

    private static BookText Book(params TextParagraph[] paragraphs)
    {
        return new BookText(paragraphs, []);
    }

    private static TextParagraph Body(Guid pageId, string text, bool startsPage = false)
    {
        return new TextParagraph(pageId, text, TextParagraphKind.Paragraph, startsPage);
    }

    private static TextParagraph Heading(Guid pageId, string text, bool startsPage = false)
    {
        return new TextParagraph(pageId, text, TextParagraphKind.Heading, startsPage);
    }
}
