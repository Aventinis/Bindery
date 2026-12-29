using Bindery.Core.Text;

namespace Bindery.Text.PostProcessing;

/// <summary>The lines of a page while the post-processing removes page numbers, headers and footers.</summary>
internal sealed class PageDraft(Guid pageId, IEnumerable<TextLine> lines)
{
    public Guid PageId { get; } = pageId;

    /// <summary>The lines still in the text, in reading order.</summary>
    public List<TextLine> Lines { get; } = [.. lines];
}
