using Bindery.Core.Text;
using Bindery.Text.PostProcessing;

namespace Bindery.Text.Tests.PostProcessing;

public sealed class ParagraphBuilderTests
{
    [Fact]
    public void Build_StartsAParagraphAfterAShortLine()
    {
        var page = Build(
            Lines.Full("The boat drifted slowly towards the"),
            Lines.Short("shore."),
            Lines.Full("Nobody on the beach saw it come in"),
            Lines.Full("until the keel scraped over the"));

        Assert.Equal([["The boat drifted slowly towards the", "shore."], ["Nobody on the beach saw it come in", "until the keel scraped over the"]], Paragraphs(page));
    }

    [Fact]
    public void Build_StartsAParagraphAtAnIndentedLine()
    {
        // The paragraph's last line happens to fill the column, so only the indent shows the new paragraph.
        var page = Build(
            Lines.Full("The boat drifted slowly towards the"),
            Lines.Full("shore and stopped in the soft sand."),
            Lines.Indented("Nobody on the beach saw it come in"),
            Lines.Full("until the keel scraped over the"));

        Assert.Equal(2, page.Paragraphs.Count);
        Assert.Equal("Nobody on the beach saw it come in", page.Paragraphs[1].Lines[0]);
    }

    [Fact]
    public void Build_IgnoresAMarginThatDriftsOnACurvedPage()
    {
        // Towards the gutter every line starts a little further right; none is indented against its neighbours.
        var lines = Enumerable.Range(0, 8)
            .Select(index => Lines.At("line " + index, 0, indent: index * 0.25, rightGap: 0))
            .ToArray();

        Assert.Single(Build(lines).Paragraphs);
    }

    [Fact]
    public void Build_DoesNotTakeAFragmentFarRightForAnIndent()
    {
        var page = Build(
            Lines.At("of the line", 0, indent: 16, rightGap: 0),
            Lines.Full("The boat drifted slowly towards the"),
            Lines.Full("shore and stopped in the soft sand."));

        Assert.Single(page.Paragraphs);
        Assert.False(page.StartsParagraph);
    }

    [Fact]
    public void Build_StartsAParagraphWithEveryBlock()
    {
        var page = Build(Lines.Full("The boat drifted slowly towards the"), Lines.Full("shore and stopped in the soft sand.", block: 1));

        Assert.Equal(2, page.Paragraphs.Count);
    }

    [Fact]
    public void Build_KeepsAHeadingApartAndJoinsItsLines()
    {
        var page = Build(
            Lines.Centred("The Silver", height: 2),
            Lines.Centred("Lake", height: 2),
            Lines.Indented("The boat drifted slowly towards the", block: 1),
            Lines.Full("shore.", block: 1));

        Assert.Equal(TextParagraphKind.Heading, page.Paragraphs[0].Kind);
        Assert.Equal(["The Silver", "Lake"], page.Paragraphs[0].Lines);
        Assert.Equal(TextParagraphKind.Paragraph, page.Paragraphs[1].Kind);
        Assert.True(page.StartsParagraph);
    }

    [Fact]
    public void Build_SeparatesHeadingLinesOfDifferentSize()
    {
        var page = Build(Lines.Centred("CHAPTER TEN", height: 1.5), Lines.Centred("The Silver Lake", height: 2.5), Lines.Full("The boat drifted", block: 1));

        Assert.Equal(3, page.Paragraphs.Count);
        Assert.Equal(TextParagraphKind.Heading, page.Paragraphs[1].Kind);
    }

    [Fact]
    public void Build_SplitsADialoguePageIntoItsLines()
    {
        var page = Build(
            Lines.Short("‘Are you coming?’", indent: 1.5),
            Lines.Short("‘Not yet.’", indent: 1.5),
            Lines.Short("‘Then hurry.’", indent: 1.5),
            Lines.Indented("She left the room without another"),
            Lines.Short("word."));

        Assert.Equal(4, page.Paragraphs.Count);
    }

    [Fact]
    public void Build_TellsWhetherThePageStartsAndEndsAParagraph()
    {
        var running = Build(Lines.Full("towards the shore and stopped in the"), Lines.Full("soft sand, where it lay all night and"));
        var complete = Build(Lines.Indented("The boat drifted slowly towards the"), Lines.Short("shore."));

        Assert.False(running.StartsParagraph);
        Assert.False(running.EndsParagraph);
        Assert.True(complete.StartsParagraph);
        Assert.True(complete.EndsParagraph);
    }

    [Fact]
    public void Build_EndsAParagraphOfPlainTextAtAShortLineWithASentenceEnd()
    {
        var page = Build(
            Lines.Plain("The boat drifted slowly towards the shore"),
            Lines.Plain("and stopped in the soft sand at last."),
            Lines.Plain("It lay there."),
            Lines.Plain("Nobody on the beach saw it come in and"),
            Lines.Plain("nobody heard the keel scrape over the"));

        Assert.Equal(2, page.Paragraphs.Count);
        Assert.Equal("It lay there.", page.Paragraphs[0].Lines[^1]);
        Assert.False(page.EndsParagraph);
    }

    [Fact]
    public void Build_EndsAParagraphOfPlainTextAtABlankLine()
    {
        var page = Build(Lines.Plain("The boat drifted slowly towards the shore"), Lines.Plain("Nobody saw it", block: 1));

        Assert.Equal(2, page.Paragraphs.Count);
    }

    [Theory]
    [InlineData("and stopped.", true)]
    [InlineData("‘and stopped?’", true)]
    [InlineData("and stopped »Halt!«", true)]
    [InlineData("and stopped,", false)]
    [InlineData("and stopped in the", false)]
    public void Build_EndsAPageOfPlainTextAtASentenceEnd(string lastLine, bool ends)
    {
        var page = Build(Lines.Plain("The boat drifted slowly towards the shore"), Lines.Plain(lastLine));

        Assert.Equal(ends, page.EndsParagraph);
    }

    [Fact]
    public void Build_JoinsMarkedHeadingLinesOfOneBlockIntoOneHeading()
    {
        var page = Build(
            new TextLine("Chapter Two", 0, null, IsHeading: true),
            new TextLine("The Storm", 0, null, IsHeading: true),
            Lines.Plain("The morning came with rain"),
            Lines.Plain("and wind."));

        Assert.Equal([["Chapter Two", "The Storm"], ["The morning came with rain", "and wind."]], Paragraphs(page));
        Assert.Equal([TextParagraphKind.Heading, TextParagraphKind.Paragraph], page.Paragraphs.Select(paragraph => paragraph.Kind));
        Assert.True(page.StartsParagraph);
    }

    [Fact]
    public void Build_LetsTheMetricsOfEditedTextKeepAParagraphRunningOnAtThePagesEdges()
    {
        // Both lines fill the column: the page neither starts nor ends a paragraph, although the text alone
        // would end it at the sentence end.
        var page = Build(
            Edited(Lines.Full("towards the shore. It stopped in the")),
            Edited(Lines.Full("soft sand and lay there all night.")));

        Assert.False(page.StartsParagraph);
        Assert.False(page.EndsParagraph);
    }

    [Fact]
    public void Build_StartsEditedTextAtAnIndentedFirstLine()
    {
        var page = Build(
            Edited(Lines.Indented("‘Come here,’ she called across the")),
            Edited(Lines.Full("water, but nobody on the boat heard")));

        Assert.True(page.StartsParagraph);
    }

    [Fact]
    public void Build_StartsEditedTextAtAnIndentedParagraphOfOneLine()
    {
        // The blank line after the one-line paragraph is the user's; the column goes on below it.
        var page = Build(
            Edited(Lines.Short("He nodded.", indent: 1.5)),
            Edited(Lines.Indented("Nobody on the beach saw it come in", block: 1)),
            Edited(Lines.Full("until the keel scraped over the", block: 1)));

        Assert.True(page.StartsParagraph);
    }

    [Fact]
    public void Build_DoesNotCompareTheIndentOfEditedTextAcrossAGap()
    {
        var page = Build(
            Edited(Lines.At("A Journey North", 0, indent: 1.5, rightGap: 15)),
            Edited(Lines.At("The boat drifted slowly towards the", 1, indent: 0, rightGap: 0, gapBefore: 2)),
            Edited(Lines.Full("shore and stopped in the soft sand", block: 1)));

        Assert.False(page.StartsParagraph);
    }

    [Fact]
    public void Build_KeepsTheParagraphsOfEditedTextAsWritten()
    {
        // The user joined two paragraphs: the indent the photo shows does not split them again.
        var page = Build(
            Edited(Lines.Full("The boat drifted slowly towards the")),
            Edited(Lines.Full("shore and stopped in the soft sand,")),
            Edited(Lines.Indented("and nobody on the beach saw it come")),
            Edited(Lines.Full("in until the keel scraped over the")));

        Assert.Single(page.Paragraphs);
    }

    [Fact]
    public void Build_TakesNoHeadingFromTheMetricsOfEditedText()
    {
        // The user removed the heading marker of a centred line.
        var page = Build(
            Edited(Lines.Centred("The Silver Lake", height: 2)),
            Edited(Lines.Full("The boat drifted slowly towards the", block: 1)),
            Edited(Lines.Full("shore and stopped in the soft sand", block: 1)));

        Assert.All(page.Paragraphs, paragraph => Assert.Equal(TextParagraphKind.Paragraph, paragraph.Kind));
    }

    [Fact]
    public void Build_ThrowsForAPageWithoutLines()
    {
        Assert.Throws<ArgumentException>(() => Build());
    }

    private static PageParagraphs Build(params TextLine[] lines)
    {
        return ParagraphBuilder.Build(new PageDraft(Guid.CreateVersion7(), lines));
    }

    /// <summary>The line as read from edited text, with the metrics of the recognized line it matches.</summary>
    private static TextLine Edited(TextLine line)
    {
        return line with { IsFromText = true };
    }

    private static List<List<string>> Paragraphs(PageParagraphs page)
    {
        return [.. page.Paragraphs.Select(paragraph => paragraph.Lines)];
    }
}
