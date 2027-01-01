using Bindery.Core.Models;
using Bindery.Core.Text;

namespace Bindery.Text.Chapters;

/// <inheritdoc cref="IChapterDivider"/>
/// <remarks>
/// Each chapter start is resolved to the position of a paragraph in the book text; chapters that resolve to the
/// same paragraph as an earlier one, or to none, have no text of their own and are left out. Pictures within a text
/// page (#92) do not count as paragraphs of their page; those right before a chapter's first paragraph on the same
/// page open the chapter, as a picture above a chapter heading does.
/// </remarks>
internal sealed class ChapterDivider : IChapterDivider
{
    public IReadOnlyList<ChapterText> Divide(BookText text, IReadOnlyList<Guid> pageOrder, IReadOnlyList<Chapter> chapters)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(pageOrder);
        ArgumentNullException.ThrowIfNull(chapters);

        var paragraphs = text.Paragraphs;
        var order = PageIndices(pageOrder);
        var starts = new List<(int Position, Chapter Chapter)>();

        foreach (var chapter in chapters)
        {
            if (Resolve(paragraphs, order, chapter) is { } position && starts.All(start => start.Position != position))
            {
                starts.Add((position, chapter));
            }
        }

        starts.Sort((first, second) => first.Position.CompareTo(second.Position));

        return Sections(paragraphs, starts);
    }

    private static List<ChapterText> Sections(IReadOnlyList<TextParagraph> paragraphs, List<(int Position, Chapter Chapter)> starts)
    {
        var sections = new List<ChapterText>(starts.Count + 1);
        var frontEnd = starts.Count > 0 ? starts[0].Position : paragraphs.Count;

        if (frontEnd > 0)
        {
            sections.Add(new ChapterText(null, null, Slice(paragraphs, 0, frontEnd)));
        }

        for (var index = 0; index < starts.Count; index++)
        {
            var end = index + 1 < starts.Count ? starts[index + 1].Position : paragraphs.Count;
            var (position, chapter) = starts[index];
            sections.Add(new ChapterText(chapter.Id, chapter.Title, Slice(paragraphs, position, end), chapter.Level));
        }

        return sections;
    }

    /// <summary>
    /// The position of the chapter's first paragraph: the paragraph it names, else the last one that begins on its
    /// page, else the first one after its page; <see langword="null"/> if there is none or the page is unknown.
    /// </summary>
    private static int? Resolve(IReadOnlyList<TextParagraph> paragraphs, Dictionary<Guid, int> order, Chapter chapter)
    {
        if (!order.TryGetValue(chapter.StartPageId, out var pageIndex))
        {
            return null;
        }

        int? lastOnPage = null;
        var counted = 0;

        for (var position = 0; position < paragraphs.Count; position++)
        {
            var paragraphPage = order.GetValueOrDefault(paragraphs[position].PageId, -1);

            if (paragraphPage > pageIndex)
            {
                return lastOnPage ?? position;
            }

            if (paragraphPage != pageIndex || paragraphs[position].PictureId is not null)
            {
                continue;
            }

            if (counted == chapter.StartParagraph)
            {
                return WithPicturesBefore(paragraphs, position);
            }

            lastOnPage = position;
            counted++;
        }

        return lastOnPage;
    }

    /// <summary>The position of the first of the page's pictures right before <paramref name="position"/>, else it.</summary>
    private static int WithPicturesBefore(IReadOnlyList<TextParagraph> paragraphs, int position)
    {
        var page = paragraphs[position].PageId;
        var start = position;

        while (start > 0 && paragraphs[start - 1].PictureId is not null && paragraphs[start - 1].PageId == page)
        {
            start--;
        }

        return start;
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

    private static TextParagraph[] Slice(IReadOnlyList<TextParagraph> paragraphs, int start, int end)
    {
        var slice = new TextParagraph[end - start];

        for (var index = start; index < end; index++)
        {
            slice[index - start] = paragraphs[index];
        }

        return slice;
    }
}
