using Bindery.Core.Text;

namespace Bindery.Text.PostProcessing;

/// <inheritdoc cref="IBookTextComposer"/>
/// <remarks>
/// Runs the page furniture rules in their order (page numbers, then running headers and footers), groups each
/// page's lines into paragraphs (<see cref="ParagraphBuilder"/>), carries paragraphs across page boundaries
/// (<see cref="PageBoundary"/>), joins their lines (<see cref="LineJoiner"/>) with the book's vocabulary and restores
/// dropped opening quotation marks of dialogue (<see cref="DialogueOpening"/>). Blank pages are skipped, so a
/// paragraph may run on across them.
/// </remarks>
internal sealed class BookTextComposer(IEnumerable<IPageFurnitureRule> rules) : IBookTextComposer
{
    private readonly IReadOnlyList<IPageFurnitureRule> _rules = [.. rules];

    public BookText Compose(IReadOnlyList<PageLines> pages)
    {
        ArgumentNullException.ThrowIfNull(pages);

        var drafts = pages
            .Select(page => new PageDraft(page.PageId, page.Lines.Where(line => !string.IsNullOrWhiteSpace(line.Text))))
            .ToList();
        var removed = RemoveFurniture(drafts);
        var vocabulary = BookVocabulary.From(drafts.SelectMany(draft => draft.Lines).Select(line => line.Text));
        var paragraphs = new List<DraftParagraph>();
        PageParagraphs? previous = null;

        foreach (var draft in drafts.Where(draft => draft.Lines.Count > 0))
        {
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

        return new BookText(DialogueOpening.Apply(text, checkedPages), removed);
    }

    private static TextParagraph ToText(DraftParagraph paragraph, BookVocabulary vocabulary)
    {
        var text = LineJoiner.Join(paragraph.Lines, vocabulary);

        return new TextParagraph(paragraph.PageId, text, paragraph.Kind, paragraph.StartsPage);
    }

    /// <summary>Applies the rules and returns what they removed, in page order.</summary>
    private List<RemovedLine> RemoveFurniture(List<PageDraft> drafts)
    {
        var removed = _rules.SelectMany(rule => rule.Apply(drafts)).ToList();
        var order = drafts
            .Select((draft, index) => (draft.PageId, index))
            .GroupBy(entry => entry.PageId)
            .ToDictionary(group => group.Key, group => group.First().index);

        return [.. removed.OrderBy(line => order[line.PageId])];
    }
}
