using Bindery.Core.Text;

namespace Bindery.Pipeline.Text;

/// <summary>
/// Places the illustration pages in the book text, each where the reader reaches it: before the first paragraph that
/// begins on a later page. A paragraph that runs on across the illustration page stays whole, so the picture follows
/// it and never cuts a sentence.
/// </summary>
internal static class IllustrationPlacement
{
    /// <summary>
    /// Returns <paramref name="text"/> with one <see cref="TextParagraphKind.Illustration"/> paragraph per page of
    /// <paramref name="illustrationPages"/> that <paramref name="pageOrder"/> holds, in reading order. Illustrations
    /// on consecutive pages keep their order; the removed lines stay as they are.
    /// </summary>
    public static BookText Insert(BookText text, IReadOnlyList<Guid> pageOrder, IReadOnlySet<Guid> illustrationPages)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(pageOrder);
        ArgumentNullException.ThrowIfNull(illustrationPages);

        if (illustrationPages.Count == 0)
        {
            return text;
        }

        var order = PageIndices(pageOrder);
        var illustrations = pageOrder.Where(illustrationPages.Contains).Distinct().ToList();
        var paragraphs = new List<TextParagraph>(text.Paragraphs.Count + illustrations.Count);
        var next = 0;

        foreach (var paragraph in text.Paragraphs)
        {
            var page = order.GetValueOrDefault(paragraph.PageId, -1);

            while (next < illustrations.Count && page > order[illustrations[next]])
            {
                paragraphs.Add(Picture(illustrations[next]));
                next++;
            }

            paragraphs.Add(paragraph);
        }

        for (; next < illustrations.Count; next++)
        {
            paragraphs.Add(Picture(illustrations[next]));
        }

        return new BookText(paragraphs, text.RemovedLines);
    }

    private static TextParagraph Picture(Guid pageId)
    {
        return new TextParagraph(pageId, string.Empty, TextParagraphKind.Illustration, StartsPage: true);
    }

    private static Dictionary<Guid, int> PageIndices(IReadOnlyList<Guid> pageOrder)
    {
        var indices = new Dictionary<Guid, int>(pageOrder.Count);

        for (var index = 0; index < pageOrder.Count; index++)
        {
            indices.TryAdd(pageOrder[index], index);
        }

        return indices;
    }
}
