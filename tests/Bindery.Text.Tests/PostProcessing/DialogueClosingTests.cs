using Bindery.Core.Text;
using Bindery.Text.PostProcessing;

namespace Bindery.Text.Tests.PostProcessing;

public sealed class DialogueClosingTests
{
    private static readonly Guid _page = Guid.CreateVersion7();

    [Theory]
    [InlineData("»Komm her, sagte er.", "»Komm her«, sagte er.")]
    [InlineData("»Kommst du?, fragte Anna.", "»Kommst du?«, fragte Anna.")]
    [InlineData("»Komm her!, rief der Bäcker.", "»Komm her!«, rief der Bäcker.")]
    [InlineData("»Kommst du? fragte Anna.", "»Kommst du?« fragte Anna.")]
    [InlineData("„Komm her, sagte er.", "„Komm her“, sagte er.")]
    [InlineData("'Come here, said Anna.", "'Come here,' said Anna.")]
    [InlineData("“Are you coming? asked Ben.", "“Are you coming?” asked Ben.")]
    [InlineData("‘Come here, she said.", "‘Come here,’ she said.")]
    public void Apply_ClosesTheQuotationBeforeTheSpeechTag(string text, string expected)
    {
        Assert.Equal(expected, Repair(text));
    }

    [Fact]
    public void Apply_ClosesBeforeTheNextQuotationOpens()
    {
        Assert.Equal("»Ja«, sagte er. »Und jetzt?«", Repair("»Ja, sagte er. »Und jetzt?«"));
    }

    [Fact]
    public void Apply_ClosesSeveralQuotations()
    {
        Assert.Equal(
            "»Ja«, sagte er. »Nein«, sagte sie.",
            Repair("»Ja, sagte er. »Nein, sagte sie."));
    }

    [Fact]
    public void Apply_ClosesAQuotationThatOpensAfterNarration()
    {
        Assert.Equal("Anna sah auf. »Komm her«, sagte sie.", Repair("Anna sah auf. »Komm her, sagte sie."));
    }

    [Theory]
    [InlineData("»Komm her«, sagte er.")]
    [InlineData("»Nimm den Bus, sagt der. Und dann ging er.«")]
    [InlineData("»Komm her, sagte er, und ich kam.«")]
    [InlineData("Komm her, sagte er.")]
    [InlineData("»Komm her. Sagte er nichts?")]
    [InlineData("»Als er kam, ging er.")]
    public void Apply_LeavesAParagraphWithoutAMissingClosingMark(string text)
    {
        Assert.Equal(text, Repair(text));
    }

    [Fact]
    public void Apply_LeavesEditedPagesAndHeadingsAlone()
    {
        var edited = new TextParagraph(_page, "»Komm her, sagte er.", TextParagraphKind.Paragraph);
        var heading = new TextParagraph(Guid.CreateVersion7(), "»Komm her, sagte er.", TextParagraphKind.Heading);

        var repaired = DialogueClosing.Apply([edited, heading], new HashSet<Guid> { _page });

        Assert.Equal([edited, heading], repaired);
    }

    [Fact]
    public void Apply_KeepsThePageAndKindOfARepairedParagraph()
    {
        var paragraph = new TextParagraph(_page, "»Komm her, sagte er.", TextParagraphKind.Paragraph, StartsPage: true);

        var repaired = Assert.Single(DialogueClosing.Apply([paragraph], new HashSet<Guid>()));

        Assert.Equal(paragraph with { Text = "»Komm her«, sagte er." }, repaired);
    }

    [Fact]
    public void Apply_NoParagraphs()
    {
        Assert.Empty(DialogueClosing.Apply([], new HashSet<Guid>()));
    }

    private static string Repair(string text)
    {
        var paragraph = new TextParagraph(_page, text, TextParagraphKind.Paragraph);

        return Assert.Single(DialogueClosing.Apply([paragraph], new HashSet<Guid>())).Text;
    }
}
