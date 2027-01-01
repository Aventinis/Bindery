using Bindery.Core.Text;
using Bindery.Text.PostProcessing;

namespace Bindery.Text.Tests.PostProcessing;

public sealed class DialogueRepairTests
{
    [Fact]
    public void Apply_AClosedQuotationNoLongerRunsIntoTheNextParagraph()
    {
        var paragraphs = Paragraphs("»Ich bin gleich zurück, sagte Ben.", "Dann gehen wir los,« sagte Anna.");

        var repaired = DialogueRepair.Apply(paragraphs, new HashSet<Guid>());

        Assert.Equal(["»Ich bin gleich zurück«, sagte Ben.", "»Dann gehen wir los,« sagte Anna."], Texts(repaired));
    }

    [Fact]
    public void Apply_MarksDialogueWithoutMarksAfterClosingTheBookStyle()
    {
        var paragraphs = Paragraphs([.. Enumerable.Repeat("»Ja, sagte er.", 5), "Nein, sagte sie."]);

        var repaired = DialogueRepair.Apply(paragraphs, new HashSet<Guid>());

        Assert.Equal([.. Enumerable.Repeat("»Ja«, sagte er.", 5), "»Nein«, sagte sie."], Texts(repaired));
    }

    [Fact]
    public void Apply_LeavesAnEditedPage()
    {
        var page = Guid.CreateVersion7();
        var paragraph = new TextParagraph(page, "»Ich bin gleich zurück, sagte Ben.", TextParagraphKind.Paragraph);

        var repaired = DialogueRepair.Apply([paragraph], new HashSet<Guid> { page });

        Assert.Equal([paragraph], repaired);
    }

    private static List<TextParagraph> Paragraphs(params string[] texts)
    {
        return [.. texts.Select(text => new TextParagraph(Guid.CreateVersion7(), text, TextParagraphKind.Paragraph))];
    }

    private static List<string> Texts(IReadOnlyList<TextParagraph> paragraphs)
    {
        return [.. paragraphs.Select(paragraph => paragraph.Text)];
    }
}
