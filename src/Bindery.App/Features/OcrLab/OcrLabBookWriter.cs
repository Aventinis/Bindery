using System.Globalization;
using System.Text;
using Bindery.Core.Text;

namespace Bindery.App.Features.OcrLab;

/// <summary>
/// Runs the text post-processing (#10) over the text pages of a lab variant as if they were one book and writes
/// <c>book.txt</c> (paragraphs separated by a blank line, headings marked with <c>#</c>) and <c>removed.tsv</c>
/// (page, reason and text of every line left out) and <c>chapters.tsv</c> (page, paragraph and title of every
/// suggested chapter, #11). All stay on the device like the recognized text.
/// </summary>
internal sealed class OcrLabBookWriter(
    IPageLineExtractor lineExtractor,
    IBookTextComposer composer,
    IChapterSuggester chapterSuggester)
{
    /// <summary>An empty book to collect a variant's text pages in.</summary>
    public OcrLabBook NewBook()
    {
        return new OcrLabBook(lineExtractor);
    }

    public async Task WriteAsync(OcrLabBook book, string outputDirectory, CancellationToken cancellationToken)
    {
        var text = composer.Compose(book.Pages);

        await File.WriteAllTextAsync(Path.Combine(outputDirectory, "book.txt"), FormatParagraphs(text, book), cancellationToken);
        await File.WriteAllTextAsync(Path.Combine(outputDirectory, "removed.tsv"), FormatRemoved(text, book), cancellationToken);

        // The samples have no book title; a heading that repeats one cannot be recognized here.
        var chapters = chapterSuggester.Suggest(text, string.Empty);
        await File.WriteAllTextAsync(Path.Combine(outputDirectory, "chapters.tsv"), FormatChapters(chapters, book), cancellationToken);
    }

    private static string FormatChapters(IReadOnlyList<ChapterSuggestion> chapters, OcrLabBook book)
    {
        var builder = new StringBuilder("page\tparagraph\ttitle\n");

        foreach (var chapter in chapters)
        {
            builder.Append(CultureInfo.InvariantCulture, $"{book.NameOf(chapter.PageId)}\t{chapter.Paragraph}\t{chapter.Title}\n");
        }

        return builder.ToString();
    }

    private static string FormatParagraphs(BookText text, OcrLabBook book)
    {
        var builder = new StringBuilder();
        Guid? page = null;

        foreach (var paragraph in text.Paragraphs)
        {
            if (paragraph.PageId != page)
            {
                builder.Append(CultureInfo.InvariantCulture, $"[{book.NameOf(paragraph.PageId)}]\n\n");
                page = paragraph.PageId;
            }

            var marker = paragraph.Kind == TextParagraphKind.Heading ? "# " : string.Empty;
            builder.Append(CultureInfo.InvariantCulture, $"{marker}{paragraph.Text}\n\n");
        }

        return builder.ToString();
    }

    private static string FormatRemoved(BookText text, OcrLabBook book)
    {
        var builder = new StringBuilder("page\treason\ttext\n");

        foreach (var line in text.RemovedLines)
        {
            builder.Append(CultureInfo.InvariantCulture, $"{book.NameOf(line.PageId)}\t{line.Reason}\t{line.Text}\n");
        }

        return builder.ToString();
    }
}
