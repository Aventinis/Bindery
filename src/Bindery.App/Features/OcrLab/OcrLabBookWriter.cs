using System.Globalization;
using System.Text;
using Bindery.Core.Models;
using Bindery.Core.Text;

namespace Bindery.App.Features.OcrLab;

/// <summary>
/// Runs the text post-processing (#10) over the text pages of a lab variant as if they were one book and writes
/// <c>book.txt</c> (paragraphs separated by a blank line, headings marked with <c>#</c>) and <c>removed.tsv</c>
/// (page, reason and text of every line left out), <c>contents.tsv</c> (page number and title of every entry of
/// the contents pages, #53) and <c>chapters.tsv</c> (page, paragraph, level and title of every suggested chapter,
/// checked against the contents, and whether its title comes from them, #11, #52). All stay on the device like the recognized
/// text.
/// </summary>
internal sealed class OcrLabBookWriter(
    IPageLineExtractor lineExtractor,
    IContentsReader contentsReader,
    IBookTextComposer composer,
    IChapterSuggester chapterSuggester,
    IContentsChapterMatcher contentsMatcher)
{
    /// <summary>An empty book to collect a variant's pages in.</summary>
    public OcrLabBook NewBook()
    {
        return new OcrLabBook(lineExtractor, contentsReader);
    }

    public async Task WriteAsync(OcrLabBook book, string outputDirectory, CancellationToken cancellationToken)
    {
        var text = composer.Compose(book.Pages);

        await File.WriteAllTextAsync(Path.Combine(outputDirectory, "book.txt"), FormatParagraphs(text, book), cancellationToken);
        await File.WriteAllTextAsync(Path.Combine(outputDirectory, "removed.tsv"), FormatRemoved(text, book), cancellationToken);

        await File.WriteAllTextAsync(Path.Combine(outputDirectory, "contents.tsv"), FormatContents(book.Contents), cancellationToken);

        // The samples have no book title; a heading that repeats one cannot be recognized here.
        var suggestions = chapterSuggester.Suggest(text, string.Empty);
        var chapters = contentsMatcher.Match(text, book.PageOrder, book.Contents, suggestions);
        await File.WriteAllTextAsync(Path.Combine(outputDirectory, "chapters.tsv"), FormatChapters(chapters, book), cancellationToken);
    }

    private static string FormatContents(IReadOnlyList<ContentsEntry> contents)
    {
        var builder = new StringBuilder("page_number\ttitle\n");

        foreach (var entry in contents)
        {
            builder.Append(CultureInfo.InvariantCulture, $"{entry.PageNumber}\t{entry.Title}\n");
        }

        return builder.ToString();
    }

    private static string FormatChapters(IReadOnlyList<ChapterSuggestion> chapters, OcrLabBook book)
    {
        var titles = book.Contents.Select(entry => entry.Title).ToHashSet(StringComparer.Ordinal);
        var builder = new StringBuilder("page\tparagraph\tfrom_contents\tlevel\ttitle\n");

        foreach (var chapter in chapters)
        {
            var fromContents = titles.Contains(chapter.Title) ? "yes" : "no";
            var level = chapter.Level == ChapterLevel.Part ? "part" : "chapter";
            builder.Append(
                CultureInfo.InvariantCulture,
                $"{book.NameOf(chapter.PageId)}\t{chapter.Paragraph}\t{fromContents}\t{level}\t{chapter.Title}\n");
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
