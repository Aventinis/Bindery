using Bindery.App.Features.Shared;
using Bindery.Core.Models;
using Bindery.Core.Text;
using Page = Bindery.Core.Models.Page;

namespace Bindery.App.Features.Chapters;

/// <summary>
/// The paragraphs of the book text grouped by the page they begin on, to list those of one photo.
/// </summary>
public sealed class ParagraphCatalog
{
    /// <summary>Longer paragraphs are shortened in the list; the start is enough to recognize them.</summary>
    private const int PreviewLength = 160;

    private readonly ILookup<Guid, TextParagraph> _byPage;
    private readonly ILookup<Guid, Page> _pagesByCapture;

    public ParagraphCatalog(BookText text, IReadOnlyList<Page> pages)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(pages);

        _byPage = text.Paragraphs.ToLookup(paragraph => paragraph.PageId);
        _pagesByCapture = pages.ToLookup(page => page.CaptureId);
    }

    /// <summary>The paragraph at <paramref name="index"/> of those beginning on a page, if there is one.</summary>
    public TextParagraph? Find(Guid pageId, int index)
    {
        return _byPage[pageId].ElementAtOrDefault(index);
    }

    /// <summary>The paragraphs beginning on the pages of <paramref name="capture"/>, left page first.</summary>
    public IReadOnlyList<ParagraphItem> ItemsOf(ScanCapture capture, IReadOnlyList<Chapter> chapters, PagePlaces places)
    {
        ArgumentNullException.ThrowIfNull(capture);
        ArgumentNullException.ThrowIfNull(chapters);
        ArgumentNullException.ThrowIfNull(places);

        var starts = chapters.Select(chapter => (chapter.StartPageId, chapter.StartParagraph)).ToHashSet();
        var items = new List<ParagraphItem>();

        foreach (var page in _pagesByCapture[capture.Id].OrderBy(page => page.Side))
        {
            var index = 0;

            foreach (var paragraph in _byPage[page.Id])
            {
                var header = index == 0 ? places.Of(page.Id) : null;
                var startsHere = starts.Contains((page.Id, index));
                items.Add(new ParagraphItem(page.Id, index, Shorten(paragraph.Text), paragraph.Kind, header, startsHere));
                index++;
            }
        }

        return items;
    }

    private static string Shorten(string text)
    {
        return text.Length <= PreviewLength ? text : string.Concat(text.AsSpan(0, PreviewLength), "…");
    }
}
