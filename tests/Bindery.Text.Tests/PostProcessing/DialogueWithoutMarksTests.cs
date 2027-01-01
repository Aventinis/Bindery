using Bindery.Core.Text;
using Bindery.Text.PostProcessing;

namespace Bindery.Text.Tests.PostProcessing;

public sealed class DialogueWithoutMarksTests
{
    private static readonly Guid _page = Guid.CreateVersion7();

    /// <summary>Paragraphs that set the book's style to German guillemets.</summary>
    private static readonly string[] _german = [.. Enumerable.Repeat("»Ja«, sagte er.", 5)];

    /// <summary>Paragraphs that set the book's style to British single marks.</summary>
    private static readonly string[] _british = [.. Enumerable.Repeat("'Yes,' he said.", 5)];

    [Theory]
    [InlineData("Komm her, sagte er.", "»Komm her«, sagte er.")]
    [InlineData("Kommst du?, fragte Anna.", "»Kommst du?«, fragte Anna.")]
    [InlineData("Komm her, sagte der Bäcker.", "»Komm her«, sagte der Bäcker.")]
    [InlineData("Anna, Ben, Clara, rief Dora.", "»Anna, Ben, Clara«, rief Dora.")]
    [InlineData("Wenn du willst, sagte Ben, komme ich mit.", "»Wenn du willst«, sagte Ben, komme ich mit.")]
    [InlineData("Ja, sagte er", "»Ja«, sagte er")]
    public void Apply_MarksGermanDialogue(string text, string expected)
    {
        Assert.Equal(expected, Repair(_german, text));
    }

    [Theory]
    [InlineData("Well, fine, said Anna, turning away.", "'Well, fine,' said Anna, turning away.")]
    [InlineData("I can't stay long, he said.", "'I can't stay long,' he said.")]
    [InlineData("Where are you? asked Ben.", "'Where are you?' asked Ben.")]
    public void Apply_MarksEnglishDialogue(string text, string expected)
    {
        Assert.Equal(expected, Repair(_british, text));
    }

    [Theory]
    [InlineData("Als er kam, sagte er nichts.")]
    [InlineData("Als er kam, sagte sie leise etwas.")]
    [InlineData("Dann, fragte er, ob sie kommt.")]
    [InlineData("Er ging. Dann, sagte er.")]
    [InlineData("Wirklich? Ja, sagte er.")]
    [InlineData("und dann, sagte er.")]
    [InlineData("»Ja, sagte er.")]
    [InlineData("Ja«, sagte er.")]
    [InlineData("Er kam nach Hause und schlief.")]
    public void Apply_LeavesNarrationAndParagraphsWithMarks(string text)
    {
        Assert.Equal(text, Repair(_german, text));
    }

    [Fact]
    public void Apply_LeavesABookWhoseStyleIsUnknown()
    {
        const string text = "Komm her, sagte er.";

        Assert.Equal(text, Repair(["»Ja«, sagte er."], text));
    }

    [Fact]
    public void Apply_LeavesAParagraphThatContinuesAQuotation()
    {
        var paragraphs = Paragraphs([.. _german, "»Ich bin gleich zurück. Wartet hier.", "Komm her, sagte er."]);

        var repaired = DialogueWithoutMarks.Apply(paragraphs, new HashSet<Guid>());

        Assert.Equal("Komm her, sagte er.", repaired[^1].Text);
    }

    [Fact]
    public void Apply_LeavesEditedPagesAndHeadingsAlone()
    {
        var edited = new TextParagraph(_page, "Komm her, sagte er.", TextParagraphKind.Paragraph);
        var heading = new TextParagraph(Guid.CreateVersion7(), "Komm her, sagte er.", TextParagraphKind.Heading);
        var paragraphs = Paragraphs(_german);
        paragraphs.AddRange([edited, heading]);

        var repaired = DialogueWithoutMarks.Apply(paragraphs, new HashSet<Guid> { _page });

        Assert.Equal([edited, heading], repaired.Skip(_german.Length));
    }

    [Fact]
    public void Apply_NoParagraphs()
    {
        Assert.Empty(DialogueWithoutMarks.Apply([], new HashSet<Guid>()));
    }

    private static string Repair(string[] book, string text)
    {
        var repaired = DialogueWithoutMarks.Apply(Paragraphs([.. book, text]), new HashSet<Guid>());

        return repaired[^1].Text;
    }

    private static List<TextParagraph> Paragraphs(string[] texts)
    {
        return [.. texts.Select(text => new TextParagraph(Guid.CreateVersion7(), text, TextParagraphKind.Paragraph))];
    }
}
