using Bindery.Core.Text;

namespace Bindery.Text.PostProcessing;

/// <summary>
/// Restores quotation marks of dialogue that the recognition dropped, in the order the rules depend on each other:
/// closing marks before speech tags (<see cref="DialogueClosing"/>, #87), opening marks of spoken words that start a
/// paragraph (<see cref="DialogueOpening"/>, #50), then both marks of dialogue that lost all of them
/// (<see cref="DialogueWithoutMarks"/>, #87). A quotation closed by the first rule no longer counts as continuing into
/// the next paragraph, and the last rule finds the book's style among all marks the others restored. Closing marks at
/// the end of a paragraph are never added: the spoken words often end before it.
/// </summary>
internal static class DialogueRepair
{
    /// <summary>
    /// Returns the paragraphs with restored marks. Paragraphs that start on a page in <paramref name="checkedPages"/>
    /// (text the user edited) and headings are left as they are.
    /// </summary>
    public static IReadOnlyList<TextParagraph> Apply(IReadOnlyList<TextParagraph> paragraphs, IReadOnlySet<Guid> checkedPages)
    {
        var closed = DialogueClosing.Apply(paragraphs, checkedPages);
        var opened = DialogueOpening.Apply(closed, checkedPages);

        return DialogueWithoutMarks.Apply(opened, checkedPages);
    }
}
