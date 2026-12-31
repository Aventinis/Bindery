using Bindery.Core.Ocr;
using Bindery.Core.Text;
using Bindery.Text.PostProcessing;
using static Bindery.Text.Tests.PostProcessing.Layouts;

namespace Bindery.Text.Tests.PostProcessing;

/// <summary>
/// Edited pages composed with their recognized layouts (<see cref="Layouts"/>) keep the cues the photo shows at
/// the page's edges, which their text alone does not hold.
/// </summary>
public sealed class EditedPageEdgesTests
{
    private readonly PageLineExtractor _extractor = new();
    private readonly BookTextComposer _composer = new([new PageNumberRule(), new RunningLineRule(PageEdge.Top), new RunningLineRule(PageEdge.Bottom)]);

    [Fact]
    public void EditedText_KeepsAParagraphRunningOnToTheNextPage()
    {
        // The first page's last line fills the column although it ends like a sentence.
        var first = Page(
            Line("The boat drifted slowly towards the", 130, 0, 700),
            Line("shore and stopped in the soft sand.", 100, 1, 700),
            Line("It lay there all night, and the wind", 100, 2, 700),
            Line("rose and fell over the empty beach.", 100, 3, 700));
        var second = Page(
            Line("Nobody on the beach saw it come in", 100, 0, 700),
            Line("or heard the keel scrape over the", 100, 1, 700),
            Line("stones.", 100, 2, 240));

        Assert.Single(ComposeEdited(first, second).Paragraphs);
        Assert.Equal(2, ComposeEditedWithoutLayouts(first, second).Paragraphs.Count);
    }

    [Fact]
    public void EditedText_StartsAParagraphAtAnIndentedFirstLine()
    {
        // The first page ends with broken-off speech, which is no sentence end; only the indent shows the new paragraph.
        var first = Page(
            Line("‘Listen,’ Anna said as the boat came", 130, 0, 700),
            Line("closer to the shore, ‘I only wanted", 100, 1, 700),
            Line("to tell you that the rope is not —’", 100, 2, 700));
        var second = Page(
            Line("‘Not now. Help me with it before", 130, 0, 700),
            Line("the tide takes it.’", 100, 1, 400));

        Assert.Equal(2, ComposeEdited(first, second).Paragraphs.Count);
        Assert.Single(ComposeEditedWithoutLayouts(first, second).Paragraphs);
    }

    [Fact]
    public void EditedText_RemovesAHeaderSetApartOnTwoPages()
    {
        var pages = new[] { PageWithHeader("The boat drifted slowly towards the"), PageWithHeader("Nobody on the beach saw it come in") };

        var removed = ComposeEdited(pages).RemovedLines;

        Assert.Equal(2, removed.Count);
        Assert.All(removed, line => Assert.Equal(RemovedLineReason.RunningHeader, line.Reason));
        Assert.Empty(ComposeEditedWithoutLayouts(pages).RemovedLines);
    }

    private static OcrResult PageWithHeader(string firstLine)
    {
        return Page(
            Line("THE SILVER LAKE", 320, 0, 480),
            Line(firstLine, 130, 2, 700),
            Line("shore and stopped in the soft sand", 100, 3, 700),
            Line("where it lay all night until the", 100, 4, 700));
    }

    /// <summary>The book text of the pages saved unchanged as edited text, read with their layouts.</summary>
    private BookText ComposeEdited(params OcrResult[] layouts)
    {
        return _composer.Compose([.. layouts.Select(layout => _extractor.FromText(Guid.CreateVersion7(), Edited(layout), layout))]);
    }

    private BookText ComposeEditedWithoutLayouts(params OcrResult[] layouts)
    {
        return _composer.Compose([.. layouts.Select(layout => _extractor.FromText(Guid.CreateVersion7(), Edited(layout)))]);
    }

    /// <summary>The recognized lines as the user would save them: a blank line after the header row.</summary>
    private static string Edited(OcrResult layout)
    {
        var lines = layout.Blocks.SelectMany(block => block.Lines).Select(line => line.Text).ToList();

        return lines[0] == "THE SILVER LAKE" ? lines[0] + "\n\n" + string.Join('\n', lines.Skip(1)) : string.Join('\n', lines);
    }
}
