using Bindery.Core.Text;

namespace Bindery.Text.PostProcessing;

/// <summary>
/// Keeps track of where the pictures of a page (#92) sit among its lines while the post-processing removes blank lines,
/// page numbers, headers and footers, and places them after the paragraphs that begin above them.
/// </summary>
internal sealed class PagePictureAnchors
{
    private readonly Dictionary<TextLine, int> _positions;
    private readonly IReadOnlyList<PageLinePicture> _pictures;

    private PagePictureAnchors(PageLines page)
    {
        _pictures = page.Pictures;
        _positions = new Dictionary<TextLine, int>(ReferenceEqualityComparer.Instance);

        for (var index = 0; index < page.Lines.Count; index++)
        {
            _positions.TryAdd(page.Lines[index], index);
        }
    }

    /// <summary>The pictures of <paramref name="page"/>, tied to its lines as they are now.</summary>
    public static PagePictureAnchors Of(PageLines page)
    {
        ArgumentNullException.ThrowIfNull(page);

        return new PagePictureAnchors(page);
    }

    /// <summary>
    /// Places the pictures once the page's paragraphs are known: each after the paragraphs that began before it – those
    /// of earlier pages, <paramref name="earlier"/> of them, and the page's own that start on a line above it.
    /// </summary>
    /// <param name="pageId">The page.</param>
    /// <param name="remaining">The page's lines still in the text.</param>
    /// <param name="earlier">How many paragraphs began on earlier pages, including one that runs on into this page.</param>
    /// <param name="started">The line counts of the paragraphs that begin on the page, in reading order.</param>
    /// <param name="continued">The number of leading remaining lines that belong to a paragraph from an earlier page.</param>
    public IEnumerable<BookPicture> Place(
        Guid pageId,
        IReadOnlyList<TextLine> remaining,
        int earlier,
        IReadOnlyList<int> started,
        int continued)
    {
        foreach (var picture in _pictures)
        {
            var linesAbove = remaining.Count(line => _positions.GetValueOrDefault(line, int.MaxValue) < picture.LineIndex);
            var position = earlier;
            var start = continued;

            foreach (var lineCount in started)
            {
                if (start >= linesAbove)
                {
                    break;
                }

                position++;
                start += lineCount;
            }

            yield return new BookPicture(picture.PictureId, pageId, position);
        }
    }
}
