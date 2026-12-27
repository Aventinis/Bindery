using Bindery.Core.Text;

namespace Bindery.App.Features.Chapters;

/// <summary>
/// A paragraph that begins on the photo shown while choosing where a chapter starts.
/// </summary>
/// <param name="PageId">The page the paragraph begins on.</param>
/// <param name="Paragraph">Which of the paragraphs beginning on the page it is, counted from 0.</param>
/// <param name="Text">The paragraph, shortened for the list.</param>
/// <param name="Kind">Running text or a heading.</param>
/// <param name="PageHeader">The page's label above its first paragraph, else <see langword="null"/>.</param>
/// <param name="StartsChapter">Whether a chapter already starts at this paragraph.</param>
public sealed record ParagraphItem(
    Guid PageId,
    int Paragraph,
    string Text,
    TextParagraphKind Kind,
    string? PageHeader,
    bool StartsChapter)
{
    public bool IsHeading => Kind == TextParagraphKind.Heading;

    public bool HasPageHeader => PageHeader is not null;
}
