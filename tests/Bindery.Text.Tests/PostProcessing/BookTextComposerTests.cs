using Bindery.Core.Text;
using Bindery.Text.PostProcessing;

namespace Bindery.Text.Tests.PostProcessing;

public sealed class BookTextComposerTests
{
    private readonly BookTextComposer _composer = new([new PageNumberRule(), new RunningLineRule(PageEdge.Top), new RunningLineRule(PageEdge.Bottom)]);

    [Fact]
    public void Compose_JoinsLinesIntoParagraphs()
    {
        var page = Lines.Page(
            Lines.Indented("The boat drifted slowly towards the"),
            Lines.Short("shore."),
            Lines.Indented("Nobody on the beach saw it come"),
            Lines.Short("in."));

        var text = _composer.Compose([page]);

        Assert.Equal(["The boat drifted slowly towards the shore.", "Nobody on the beach saw it come in."], Texts(text));
        Assert.All(text.Paragraphs, paragraph => Assert.Equal(page.PageId, paragraph.PageId));
    }

    [Fact]
    public void Compose_CarriesAParagraphOnToTheNextPage()
    {
        var first = Lines.Page(Lines.Indented("The boat drifted slowly towards the"), Lines.Full("shore, where nobody on the beach"));
        var second = Lines.Page(Lines.Full("saw it come in until the keel"), Lines.Short("scraped the sand."));

        var text = _composer.Compose([first, second]);

        var paragraph = Assert.Single(text.Paragraphs);
        Assert.Equal("The boat drifted slowly towards the shore, where nobody on the beach saw it come in until the keel scraped the sand.", paragraph.Text);
        Assert.Equal(first.PageId, paragraph.PageId);
    }

    [Fact]
    public void Compose_JoinsAWordBrokenAcrossTwoPages()
    {
        var first = Lines.Page(Lines.Indented("The boat drifted slowly towards the"), Lines.Full("shore in the late after-"));
        var second = Lines.Page(Lines.Short("noon."));

        Assert.Equal(["The boat drifted slowly towards the shore in the late afternoon."], Texts(_composer.Compose([first, second])));
    }

    [Fact]
    public void Compose_StartsANewParagraphWhereThePageEndsOne()
    {
        var first = Lines.Page(Lines.Indented("The boat drifted slowly towards the"), Lines.Short("shore."));
        var second = Lines.Page(Lines.Indented("Nobody on the beach saw it come"), Lines.Short("in."));

        Assert.Equal(2, _composer.Compose([first, second]).Paragraphs.Count);
    }

    [Fact]
    public void Compose_StartsANewParagraphAtAnIndentOnTheNextPage()
    {
        // The sentence ends exactly at the end of the page; the indent on the next page starts a new paragraph.
        var first = Lines.Page(Lines.Indented("The boat drifted slowly towards the"), Lines.Full("shore and stopped in the sand."));
        var second = Lines.Page(Lines.Indented("Nobody on the beach saw it come"), Lines.Full("in until the keel scraped the"), Lines.Short("sand."));

        Assert.Equal(2, _composer.Compose([first, second]).Paragraphs.Count);
    }

    [Fact]
    public void Compose_ContinuesAParagraphWhenTheNextPageStartsInLowerCase()
    {
        // The last line of the page came out short, but the next page goes on with the sentence.
        var first = Lines.Page(Lines.Indented("The boat drifted slowly towards the"), Lines.Short("shore and"));
        var second = Lines.Page(Lines.Indented("stopped in the soft sand."));

        Assert.Single(_composer.Compose([first, second]).Paragraphs);
    }

    [Fact]
    public void Compose_NeverCarriesAParagraphIntoAHeading()
    {
        var first = Lines.Page(Lines.Indented("The boat drifted slowly towards the"), Lines.Full("shore, where nobody on the beach"));
        var second = Lines.Page(Lines.Centred("CHAPTER TWO", height: 2), Lines.Indented("saw it come in until the keel", block: 1));

        var text = _composer.Compose([first, second]);

        Assert.Equal([TextParagraphKind.Paragraph, TextParagraphKind.Heading, TextParagraphKind.Paragraph], text.Paragraphs.Select(paragraph => paragraph.Kind));
    }

    [Fact]
    public void Compose_MarksTheParagraphsThatStartAtTheTopOfAPage()
    {
        var first = Lines.Page(Lines.Indented("The boat drifted slowly towards the"), Lines.Short("shore."), Lines.Indented("Nobody saw it."));
        var second = Lines.Page(Lines.Centred("CHAPTER TWO", height: 2), Lines.Indented("The keel scraped the sand.", block: 1));

        var text = _composer.Compose([first, second]);

        Assert.Equal([true, false, true, false], text.Paragraphs.Select(paragraph => paragraph.StartsPage));
    }

    [Fact]
    public void Compose_DoesNotMarkTheFirstParagraphOfAPageThatAParagraphRunsInto()
    {
        var first = Lines.Page(Lines.Indented("The boat drifted slowly towards the"), Lines.Full("shore, where nobody on the beach"));
        var second = Lines.Page(Lines.Full("saw it come in until the keel"), Lines.Short("scraped the sand."), Lines.Indented("Then it was quiet."));

        var text = _composer.Compose([first, second]);

        Assert.Equal([true, false], text.Paragraphs.Select(paragraph => paragraph.StartsPage));
        Assert.Equal(second.PageId, text.Paragraphs[1].PageId);
    }

    [Fact]
    public void Compose_CarriesAParagraphAcrossABlankPage()
    {
        var first = Lines.Page(Lines.Indented("The boat drifted slowly towards the"), Lines.Full("shore, where nobody on the beach"));
        var blank = Lines.Page();
        var third = Lines.Page(Lines.Full("saw it come in until the keel"), Lines.Short("scraped the sand."));

        Assert.Single(_composer.Compose([first, blank, third]).Paragraphs);
    }

    [Fact]
    public void Compose_RemovesPageNumbersAndRunningHeaders()
    {
        string[] endings = ["shore.", "beach.", "rocks.", "harbour."];
        var pages = Enumerable.Range(0, 4)
            .Select(index => Lines.Page(
                Lines.Centred("THE SILVER LAKE"),
                Lines.Indented("The boat drifted slowly towards the", block: 1),
                Lines.Short(endings[index], block: 1),
                Lines.Centred((index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture), block: 2, gapBefore: 1.5)))
            .ToList();

        var text = _composer.Compose(pages);

        Assert.Equal(endings.Select(ending => "The boat drifted slowly towards the " + ending), Texts(text));
        Assert.Equal(8, text.RemovedLines.Count);
        Assert.Equal(pages.SelectMany(page => new[] { page.PageId, page.PageId }), text.RemovedLines.Select(line => line.PageId));
        Assert.Equal(4, text.RemovedLines.Count(line => line.Reason == RemovedLineReason.PageNumber));
        Assert.Equal(4, text.RemovedLines.Count(line => line.Reason == RemovedLineReason.RunningHeader));
    }

    [Fact]
    public void Compose_KeepsAHyphenTheBookUsesElsewhere()
    {
        var first = Lines.Page(Lines.Indented("They took the north-south road, the"), Lines.Short("only road."));
        var second = Lines.Page(Lines.Indented("Later the north-"), Lines.Short("south road was closed."));

        Assert.Equal("Later the north-south road was closed.", _composer.Compose([first, second]).Paragraphs[^1].Text);
    }

    [Fact]
    public void Compose_UsesPlainTextOfAnEditedPage()
    {
        var first = Lines.Page(Lines.Indented("The boat drifted slowly towards the"), Lines.Full("shore, where nobody on the beach"));
        var edited = Lines.Page(
            Lines.Plain("saw it come in until the keel scraped the"),
            Lines.Plain("sand."),
            Lines.Plain("Then all was quiet again on the long beach"));

        var text = _composer.Compose([first, edited]);

        Assert.Equal(2, text.Paragraphs.Count);
        Assert.EndsWith("keel scraped the sand.", text.Paragraphs[0].Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Compose_KeepsTitlePageDedicationAndShortChapterEnds()
    {
        var title = Lines.Page(Lines.Centred("THE SILVER LAKE", height: 2.5), Lines.Centred("A Novel", block: 1), Lines.Centred("Ann Example", block: 2));
        var dedication = Lines.Page(Lines.Centred("For my sister"));
        var end = Lines.Page(Lines.Indented("They never spoke of it"), Lines.Short("again."));

        var text = _composer.Compose([title, dedication, end]);

        Assert.Equal(["THE SILVER LAKE", "A Novel", "Ann Example", "For my sister", "They never spoke of it again."], Texts(text));
        Assert.Empty(text.RemovedLines);
    }

    [Fact]
    public void Compose_ReturnsAnEmptyTextForNoPages()
    {
        var text = _composer.Compose([]);

        Assert.Empty(text.Paragraphs);
        Assert.Empty(text.RemovedLines);
    }

    [Fact]
    public void Compose_ReturnsAnEmptyTextForBlankPages()
    {
        Assert.Empty(_composer.Compose([Lines.Page(), Lines.Page(Lines.Full("   "))]).Paragraphs);
    }

    [Fact]
    public void Compose_HandlesAThousandPages()
    {
        var pages = Enumerable.Range(1, 1000)
            .Select(number => Lines.Page(
                Lines.Centred(number % 2 == 0 ? "THE SILVER LAKE" : "A JOURNEY NORTH"),
                Lines.Full("shore, where nobody on the beach saw it", block: 1),
                Lines.Short("come in.", block: 1),
                Lines.Indented("The boat drifted slowly towards the", block: 1),
                Lines.Full("shore again, where nobody on the", block: 1),
                Lines.Centred(number.ToString(System.Globalization.CultureInfo.InvariantCulture), block: 2, gapBefore: 1.5)))
            .ToList();

        var text = _composer.Compose(pages);

        Assert.Equal(2000, text.RemovedLines.Count);
        Assert.Equal(1001, text.Paragraphs.Count);
    }

    [Fact]
    public void Compose_RestoresADroppedOpeningMarkOfDialogue()
    {
        var page = Lines.Page(
            Lines.Indented("Come in, it is cold outside,' said"),
            Lines.Short("Anna."),
            Lines.Indented("Ben shook the rain off his coat and"),
            Lines.Short("stepped in."));

        var text = _composer.Compose([page]);

        Assert.Equal(["'Come in, it is cold outside,' said Anna.", "Ben shook the rain off his coat and stepped in."], Texts(text));
    }

    [Fact]
    public void Compose_RestoresADroppedClosingMarkBeforeASpeechTag()
    {
        var page = Lines.Page(
            Lines.Indented("»Komm herein, draußen ist es kalt,"),
            Lines.Short("sagte Anna."));

        var text = _composer.Compose([page]);

        Assert.Equal(["»Komm herein, draußen ist es kalt«, sagte Anna."], Texts(text));
    }

    [Fact]
    public void Compose_LeavesTheQuotationMarksOfAPageTheUserEdited()
    {
        var page = Lines.Page(Lines.Indented("Come in, it is cold outside,' said"), Lines.Short("Anna.")) with { IsChecked = true };

        Assert.Equal(["Come in, it is cold outside,' said Anna."], Texts(_composer.Compose([page])));
    }

    [Fact]
    public void Compose_RepairsAParagraphOfAnUncheckedPageAfterAnEditedOne()
    {
        var edited = Lines.Page(Lines.Indented("Ben shook the rain off his coat and"), Lines.Short("stepped in.")) with { IsChecked = true };
        var recognized = Lines.Page(Lines.Indented("Come in, it is cold outside,' said"), Lines.Short("Anna."));

        var text = _composer.Compose([edited, recognized]);

        Assert.Equal("'Come in, it is cold outside,' said Anna.", text.Paragraphs[1].Text);
    }

    private static List<string> Texts(BookText text)
    {
        return [.. text.Paragraphs.Select(paragraph => paragraph.Text)];
    }
}
