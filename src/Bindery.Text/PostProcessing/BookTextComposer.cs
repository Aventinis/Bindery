using Bindery.Core.Text;

namespace Bindery.Text.PostProcessing;

/// <inheritdoc cref="IBookTextComposer"/>
/// <remarks>
/// Runs the page furniture rules in their order (page numbers, then running headers and footers), groups each
/// page's lines into paragraphs (<see cref="ParagraphBuilder"/>), carries paragraphs across page boundaries
/// (<see cref="PageBoundary"/>), joins their lines (<see cref="LineJoiner"/>) with the book's vocabulary and restores
/// dropped quotation marks of dialogue (<see cref="DialogueRepair"/>). Blank pages are skipped, so a
/// paragraph may run on across them. The pictures within text pages are placed after the paragraphs that begin above
/// them (<see cref="PagePictureAnchors"/>, #92).
/// </remarks>
internal sealed class BookTextComposer(IEnumerable<IPageFurnitureRule> rules) : IBookTextComposer
{
    private readonly IReadOnlyList<IPageFurnitureRule> _rules = [.. rules];

    public BookText Compose(IReadOnlyList<PageLines> pages)
    {
        ArgumentNullException.ThrowIfNull(pages);

        var anchors = pages.Select(PagePictureAnchors.Of).ToList();
        var drafts = pages
            .Select(page => new PageDraft(page.PageId, page.Lines.Where(line => !string.IsNullOrWhiteSpace(line.Text))))
            .ToList();
        var removed = RemoveFurniture(drafts, pages);
        var vocabulary = BookVocabulary.From(drafts.SelectMany(draft => draft.Lines).Select(line => line.Text));
        var paragraphs = new List<DraftParagraph>();
        var pictures = new List<BookPicture>();
        PageParagraphs? previous = null;

        for (var index = 0; index < drafts.Count; index++)
        {
            var draft = drafts[index];

            if (draft.Lines.Count == 0)
            {
                pictures.AddRange(anchors[index].Place(draft.PageId, draft.Lines, paragraphs.Count, [], continued: 0));
                continue;
            }

            var page = ParagraphBuilder.Build(draft);
            var skip = 0;

            if (previous is not null && PageBoundary.Continues(previous, page))
            {
                paragraphs[^1].Lines.AddRange(page.Paragraphs[0].Lines);
                skip = 1;
            }

            var started = page.Paragraphs.Skip(skip).ToList();

            if (skip == 0 && started.Count > 0)
            {
                started[0] = started[0] with { StartsPage = true };
            }

            var continued = skip == 1 ? page.Paragraphs[0].Lines.Count : 0;
            var lineCounts = started.Select(paragraph => paragraph.Lines.Count).ToList();
            pictures.AddRange(anchors[index].Place(draft.PageId, draft.Lines, paragraphs.Count, lineCounts, continued));
            paragraphs.AddRange(started);
            previous = page;
        }

        var text = paragraphs
            .Select(paragraph => ToText(paragraph, vocabulary))
            .ToList();
        var checkedPages = pages
            .Where(page => page.IsChecked)
            .Select(page => page.PageId)
            .ToHashSet();

        return new BookText(DialogueRepair.Apply(text, checkedPages), removed) { Pictures = pictures };
    }

    private static TextParagraph ToText(DraftParagraph paragraph, BookVocabulary vocabulary)
    {
        var text = LineJoiner.Join(paragraph.Lines, vocabulary);

        return new TextParagraph(paragraph.PageId, text, paragraph.Kind, paragraph.StartsPage);
    }

    /// <summary>
    /// Applies the rules and returns what they removed, in page order, with the lines the pages already left out (the
    /// labels within pictures).
    /// </summary>
    private List<RemovedLine> RemoveFurniture(List<PageDraft> drafts, IReadOnlyList<PageLines> pages)
    {
        var removed = pages.SelectMany(page => page.RemovedLines).ToList();
        removed.AddRange(_rules.SelectMany(rule => rule.Apply(drafts)));
        var order = drafts
            .Select((draft, index) => (draft.PageId, index))
            .GroupBy(entry => entry.PageId)
            .ToDictionary(group => group.Key, group => group.First().index);

        return [.. removed.OrderBy(line => order[line.PageId])];
    }
}
