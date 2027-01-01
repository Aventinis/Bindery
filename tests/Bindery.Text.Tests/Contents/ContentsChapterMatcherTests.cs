using Bindery.Core.Models;
using Bindery.Core.Text;
using Bindery.Text.Contents;

namespace Bindery.Text.Tests.Contents;

/// <summary>A synthetic book: pages with their printed numbers and the paragraphs that begin on them. Texts are made up.</summary>
public sealed class ContentsChapterMatcherTests
{
    private readonly ContentsChapterMatcher _matcher = new();
    private readonly List<Guid> _pages = [];
    private readonly List<TextParagraph> _paragraphs = [];
    private readonly List<RemovedLine> _removed = [];

    [Fact]
    public void Match_ConfirmsASuggestionAndTakesTheTitleOfTheContents()
    {
        Page(10, "The boat drifted towards the shore.");
        var opening = Page(11, "Chapter Two", "The Silvcr Lake", "Nobody saw it come in.");

        var chapters = Match([new ContentsEntry("The Silver Lake", 11)], new ChapterSuggestion(opening, 0, "Chapter Two – The Silvcr Lake"));

        Assert.Equal([new ChapterSuggestion(opening, 0, "The Silver Lake")], chapters);
    }

    [Fact]
    public void Match_AddsAChapterWhoseHeadingWasNotRecognizedAsOne()
    {
        Page(10, "The boat drifted towards the shore.");
        var opening = Page(11, "the end of the last chapter.", "The Storm", "The wind rose in the night.");

        var chapters = Match([new ContentsEntry("The Storm", 11)]);

        Assert.Equal([new ChapterSuggestion(opening, 1, "The Storm")], chapters);
    }

    [Fact]
    public void Match_AddsAChapterAfterItsNumber()
    {
        var opening = Page(11, "3", "The Storm", "The wind rose in the night.");

        var chapters = Match([new ContentsEntry("The Storm", 11)]);

        Assert.Equal([new ChapterSuggestion(opening, 0, "The Storm")], chapters);
    }

    [Fact]
    public void Match_AddsAPartWhoseEntryNamesOne()
    {
        Page(10, "The boat drifted towards the shore.");
        var opening = Page(11, "the end of the last chapter.", "Part Two", "The wind rose in the night.");

        var chapters = Match([new ContentsEntry("Part Two", 11)]);

        Assert.Equal([new ChapterSuggestion(opening, 1, "Part Two", ChapterLevel.Part)], chapters);
    }

    [Fact]
    public void Match_AddsAPartAfterItsPartHeading()
    {
        var opening = Page(11, "Zweiter Teil", "Die Rückkehr", "Anna kam im Winter zurück.");

        var chapters = Match([new ContentsEntry("Die Rückkehr", 11)]);

        Assert.Equal([new ChapterSuggestion(opening, 0, "Die Rückkehr", ChapterLevel.Part)], chapters);
    }

    [Fact]
    public void Match_KeepsTheLevelOfAConfirmedSuggestion()
    {
        var opening = Page(11, "Part Two", "The Storm", "The wind rose in the night.");
        var suggestion = new ChapterSuggestion(opening, 0, "Part Two – The Storm", ChapterLevel.Part);

        var chapters = Match([new ContentsEntry("The Storm", 11)], suggestion);

        Assert.Equal([new ChapterSuggestion(opening, 0, "The Storm", ChapterLevel.Part)], chapters);
    }

    [Fact]
    public void Match_FindsAChapterOpeningWithoutPrintedNumberFromItsNeighbours()
    {
        Page(10, "The boat drifted towards the shore.");
        var opening = Page(null, "The Storm", "The wind rose in the night.");
        Page(12, "It did not stop until the morning.");

        var chapters = Match([new ContentsEntry("The Storm", 11)]);

        Assert.Equal([new ChapterSuggestion(opening, 0, "The Storm")], chapters);
    }

    [Fact]
    public void Match_FindsAPageWhoseHundredsTheContentsLost()
    {
        Page(90, "The Lake", "The boat drifted towards the shore.");
        var opening = Page(109, "The Storm", "The wind rose in the night.");

        var chapters = Match([new ContentsEntry("The Lake", 90), new ContentsEntry("The Storm", 9)]);

        Assert.Contains(new ChapterSuggestion(opening, 0, "The Storm"), chapters);
    }

    [Fact]
    public void Match_DoesNotTakeAParagraphThatOnlyBeginsWithTheTitle()
    {
        Page(11, "The Storm came at night and woke everybody.");

        Assert.Empty(Match([new ContentsEntry("The Storm", 11)]));
    }

    [Fact]
    public void Match_IgnoresAnEntryWhosePageTheBookDoesNotHold()
    {
        var page = Page(11, "The Storm");
        var suggestion = new ChapterSuggestion(page, 0, "The Storm");

        Assert.Equal([suggestion], Match([new ContentsEntry("The Storm", 50)], suggestion));
    }

    [Fact]
    public void Match_DropsUnconfirmedSuggestionsBetweenChaptersWhenTheContentsCoverTheBook()
    {
        var first = Page(10, "One");
        var stray = Page(11, "A Letter");
        var second = Page(12, "Two");
        var third = Page(13, "Three");
        var after = Page(14, "Appendix");
        ChapterSuggestion[] suggestions =
        [
            new(first, 0, "One"), new(stray, 0, "A Letter"), new(second, 0, "Two"), new(third, 0, "Three"), new(after, 0, "Appendix"),
        ];

        var chapters = Match([new ContentsEntry("One", 10), new ContentsEntry("Two", 12), new ContentsEntry("Three", 13)], suggestions);

        Assert.Equal([first, second, third, after], chapters.Select(chapter => chapter.PageId));
    }

    [Fact]
    public void Match_KeepsUnconfirmedSuggestionsWhenTheContentsDoNotCoverTheBook()
    {
        var first = Page(10, "One");
        var stray = Page(11, "A Letter");
        var second = Page(12, "Two");
        var third = Page(13, "Three");
        ChapterSuggestion[] suggestions = [new(first, 0, "One"), new(stray, 0, "A Letter"), new(second, 0, "Two")];

        var chapters = Match([new ContentsEntry("One", 10), new ContentsEntry("Two", 12), new ContentsEntry("Other", 13)], suggestions);

        Assert.Equal([first, stray, second], chapters.Select(chapter => chapter.PageId));
        Assert.DoesNotContain(chapters, chapter => chapter.PageId == third);
    }

    [Fact]
    public void Match_ReturnsTheSuggestionsInReadingOrder()
    {
        var first = Page(10, "One");
        var second = Page(11, "Two");

        var chapters = Match([new ContentsEntry("One", 10)], new ChapterSuggestion(second, 0, "Two"));

        Assert.Equal([first, second], chapters.Select(chapter => chapter.PageId));
    }

    [Fact]
    public void Match_ChangesNothingWithoutContents()
    {
        var page = Page(11, "The Storm");
        ChapterSuggestion[] suggestions = [new(page, 0, "The Storm")];

        Assert.Same(suggestions, _matcher.Match(Text(), _pages, [], suggestions));
    }

    private IReadOnlyList<ChapterSuggestion> Match(ContentsEntry[] contents, params ChapterSuggestion[] suggestions)
    {
        return _matcher.Match(Text(), _pages, contents, suggestions);
    }

    private BookText Text()
    {
        return new BookText(_paragraphs, _removed);
    }

    /// <summary>Adds a page with its printed number (none for <see langword="null"/>) and the paragraphs that begin on it.</summary>
    private Guid Page(int? printed, params string[] paragraphs)
    {
        var page = Guid.CreateVersion7();
        _pages.Add(page);
        _paragraphs.AddRange(paragraphs.Select((text, index) => new TextParagraph(page, text, TextParagraphKind.Paragraph, index == 0)));

        if (printed is { } number)
        {
            _removed.Add(new RemovedLine(page, number.ToString(System.Globalization.CultureInfo.InvariantCulture), RemovedLineReason.PageNumber));
        }

        return page;
    }
}
