using Bindery.Core.Text;
using Bindery.Text.Chapters;
using Bindery.Text.PostProcessing;

namespace Bindery.Text.Tests.PostProcessing;

public sealed class EditableTextFormatterTests
{
    private readonly EditableTextFormatter _formatter = new();
    private readonly PageLineExtractor _extractor = new();
    private readonly BookTextComposer _composer = new([new PageNumberRule(), new RunningLineRule(PageEdge.Top), new RunningLineRule(PageEdge.Bottom)]);

    [Fact]
    public void Format_KeepsTheLinesAndSeparatesParagraphsByABlankLine()
    {
        var page = Lines.Page(
            Lines.Indented("The boat drifted slowly towards the"),
            Lines.Short("shore."),
            Lines.Indented("Nobody on the beach saw it come"),
            Lines.Short("in."));

        Assert.Equal("The boat drifted slowly towards the\nshore.\n\nNobody on the beach saw it come\nin.", _formatter.Format(page));
    }

    [Fact]
    public void Format_MarksHeadingLines()
    {
        var page = Lines.Page(
            Lines.Centred("Chapter Two", height: 1.6),
            Lines.Centred("The Storm", block: 1),
            Lines.Indented("The morning came with rain and", block: 2),
            Lines.Short("wind.", block: 2));

        Assert.Equal("# Chapter Two\n\n# The Storm\n\nThe morning came with rain and\nwind.", _formatter.Format(page));
    }

    [Fact]
    public void Format_DoesNotMarkACentredPageNumber()
    {
        var page = Lines.Page(
            Lines.Indented("The morning came with rain and"),
            Lines.Short("wind."),
            Lines.Centred("23", block: 1));

        Assert.EndsWith("\n\n23", _formatter.Format(page), StringComparison.Ordinal);
    }

    [Fact]
    public void Format_ReturnsAnEmptyTextForAPageWithoutLines()
    {
        Assert.Equal(string.Empty, _formatter.Format(Lines.Page()));
        Assert.Equal(string.Empty, _formatter.Format(Lines.Page(Lines.Plain(" "))));
    }

    [Fact]
    public void EditedText_KeepsTheParagraphsAndHeadingsOfTheLayout()
    {
        var layout = ChapterPage();

        var fromLayout = _composer.Compose([layout]);
        var fromEdit = _composer.Compose([_extractor.FromText(layout.PageId, _formatter.Format(layout))]);

        Assert.Equal(fromLayout.Paragraphs, fromEdit.Paragraphs);
        Assert.Equal(fromLayout.RemovedLines, fromEdit.RemovedLines);
    }

    [Fact]
    public void EditedText_StillSuggestsTheChapter()
    {
        var layout = ChapterPage();
        var edited = _formatter.Format(layout).Replace("rnorning", "morning", StringComparison.Ordinal);

        var text = _composer.Compose([_extractor.FromText(layout.PageId, edited)]);
        var suggestion = Assert.Single(new ChapterSuggester().Suggest(text, "The Silver Lake"));

        Assert.Equal("Chapter Two – The Storm", suggestion.Title);
        Assert.Contains("The morning came", text.Paragraphs[2].Text, StringComparison.Ordinal);
    }

    /// <summary>The first page of a chapter: number and title, two paragraphs, a page number.</summary>
    private static PageLines ChapterPage()
    {
        return Lines.Page(
            Lines.Centred("Chapter Two", height: 1.6),
            Lines.Centred("The Storm", block: 1),
            Lines.Indented("The rnorning came with rain and", block: 2),
            Lines.Full("wind that shook the old house.", block: 2),
            Lines.Indented("Nobody in the village had seen", block: 2),
            Lines.Short("such a sky.", block: 2),
            Lines.Centred("23", block: 3));
    }
}
