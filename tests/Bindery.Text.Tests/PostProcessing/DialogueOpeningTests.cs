using Bindery.Core.Text;
using Bindery.Text.PostProcessing;

namespace Bindery.Text.Tests.PostProcessing;

public sealed class DialogueOpeningTests
{
    private static readonly Guid _page = Guid.CreateVersion7();

    [Theory]
    [InlineData("Come in, it's cold,' said Anna.", "'Come in, it's cold,' said Anna.")]
    [InlineData("Where have you been?' asked Ben.", "'Where have you been?' asked Ben.")]
    [InlineData("Not again!' Clara laughed.", "'Not again!' Clara laughed.")]
    [InlineData("Come in,’ said Anna.", "‘Come in,’ said Anna.")]
    [InlineData("Come in,\" said Anna.", "\"Come in,\" said Anna.")]
    [InlineData("Come in,” said Anna.", "“Come in,” said Anna.")]
    [InlineData("Komm rein,« sagte Anna.", "»Komm rein,« sagte Anna.")]
    [InlineData("Komm rein,“ sagte Anna.", "„Komm rein,“ sagte Anna.")]
    [InlineData("Komm rein,‹ sagte Anna.", "›Komm rein,‹ sagte Anna.")]
    public void Apply_RestoresTheOpeningMarkOfSpokenWordsThatStartTheParagraph(string text, string expected)
    {
        Assert.Equal(expected, Repair(text));
    }

    [Fact]
    public void Apply_RestoresSpeechThatIsTheWholeParagraph()
    {
        Assert.Equal("'Who is there? Is it you?'", Repair("Who is there? Is it you?'"));
    }

    [Fact]
    public void Apply_LooksPastAPluralPossessive()
    {
        Assert.Equal("'The Joneses' dog ran off,' said Anna.", Repair("The Joneses' dog ran off,' said Anna."));
    }

    [Theory]
    [InlineData("'Come in,' said Anna.")]
    [InlineData("Anna looked up. 'Come in,' she said.")]
    [InlineData("It's Anna's dog, and the Joneses' cat.")]
    [InlineData("That was the end.' Then nobody spoke.")]
    [InlineData("and then she left,' said Anna.")]
    [InlineData("He waited in the rain until the bus came.")]
    public void Apply_LeavesAParagraphWithoutAClearlyMissingOpeningMark(string text)
    {
        Assert.Equal(text, Repair(text));
    }

    [Fact]
    public void Apply_LeavesANestedQuotationAlone()
    {
        const string text = "\"She said 'come in,' and left,\" said Ben.";

        Assert.Equal(text, Repair(text));
    }

    [Fact]
    public void Apply_LeavesAParagraphThatContinuesASpeechOfThePreviousOne()
    {
        var paragraphs = Paragraphs("»Ich bin gleich zurück. Wartet hier.", "Dann gehen wir zusammen los,« sagte Anna.");

        var repaired = DialogueOpening.Apply(paragraphs, new HashSet<Guid>());

        Assert.Equal(paragraphs, repaired);
    }

    [Fact]
    public void Apply_RepairsAfterASpeechThatWasClosed()
    {
        var paragraphs = Paragraphs("»Ich bin gleich zurück«, sagte Ben.", "Dann gehen wir los,« sagte Anna.");

        var repaired = DialogueOpening.Apply(paragraphs, new HashSet<Guid>());

        Assert.Equal("»Dann gehen wir los,« sagte Anna.", repaired[1].Text);
    }

    [Fact]
    public void Apply_RepairsAfterAParagraphEndingWithAPluralPossessive()
    {
        var paragraphs = Paragraphs("He crossed the yard to the Joneses'", "Come in,' said Anna.");

        var repaired = DialogueOpening.Apply(paragraphs, new HashSet<Guid>());

        Assert.Equal("'Come in,' said Anna.", repaired[1].Text);
    }

    [Fact]
    public void Apply_LeavesAParagraphOnAPageTheUserEdited()
    {
        var paragraphs = Paragraphs("Come in,' said Anna.");

        var repaired = DialogueOpening.Apply(paragraphs, new HashSet<Guid> { _page });

        Assert.Equal("Come in,' said Anna.", Assert.Single(repaired).Text);
    }

    [Fact]
    public void Apply_LeavesAHeading()
    {
        var heading = new TextParagraph(_page, "Stop!' she cried", TextParagraphKind.Heading);

        var repaired = DialogueOpening.Apply([heading], new HashSet<Guid>());

        Assert.Same(heading, Assert.Single(repaired));
    }

    [Fact]
    public void Apply_KeepsPagesKindsAndPageStarts()
    {
        var paragraph = new TextParagraph(_page, "Come in,' said Anna.", TextParagraphKind.Paragraph, StartsPage: true);

        var repaired = Assert.Single(DialogueOpening.Apply([paragraph], new HashSet<Guid>()));

        Assert.Equal(paragraph with { Text = "'Come in,' said Anna." }, repaired);
    }

    [Fact]
    public void Apply_KeepsAnEmptyBook()
    {
        Assert.Empty(DialogueOpening.Apply([], new HashSet<Guid>()));
    }

    private static string Repair(string text)
    {
        return Assert.Single(DialogueOpening.Apply(Paragraphs(text), new HashSet<Guid>())).Text;
    }

    private static List<TextParagraph> Paragraphs(params string[] texts)
    {
        return [.. texts.Select(text => new TextParagraph(_page, text, TextParagraphKind.Paragraph))];
    }
}
