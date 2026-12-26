using Bindery.Core.Text;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>Remembers the pages it was given and turns every page's first line into a paragraph.</summary>
internal sealed class RecordingBookTextComposer : IBookTextComposer
{
    public IReadOnlyList<PageLines> Pages { get; private set; } = [];

    public BookText Compose(IReadOnlyList<PageLines> pages)
    {
        Pages = pages;

        return new BookText([.. pages.Select(page => new TextParagraph(page.PageId, page.Lines[0].Text, TextParagraphKind.Paragraph))], []);
    }
}
