using Bindery.Core.Export;
using Bindery.Core.Imaging;
using Bindery.Core.Models;
using Bindery.Core.Preparation;
using Bindery.Core.Storage;
using Bindery.Core.Text;
using Bindery.Pipeline.Processing;
using Microsoft.Extensions.Logging;

namespace Bindery.Pipeline.Export;

/// <inheritdoc cref="IBookExportService"/>
/// <remarks>
/// The cover is the cover page prepared like for recognition – cut to the page and straightened – but in colour
/// and smaller; so is the picture of every illustration page in the text, one at a time. Cover, pictures and e-book
/// are written to temporary files in the work directory first; the finished e-book is then stored in the book's
/// export folder in one move (<see cref="IBookFileStore.WriteFileAsync"/>), so an interrupted export never leaves a
/// partial e-book. A cover or picture that cannot be rendered is left out.
/// </remarks>
internal sealed partial class BookExportService(
    IBookContentService contents,
    IPageImageService images,
    IEpubWriter writer,
    IBookFileStore files,
    IBookVersionRepository versions,
    IEnumerable<IEbookRulesVersion> rules,
    PageProcessingOptions options,
    TimeProvider timeProvider,
    ILogger<BookExportService> logger) : IBookExportService
{
    /// <summary>The cover in colour, at most this long on its longer edge.</summary>
    public static readonly PagePreparationOptions CoverOptions = new() { Grayscale = false, MaxLongEdge = 1600 };

    /// <summary>The pictures of illustration pages: in colour like the cover, a size that suits e-readers.</summary>
    public static readonly PagePreparationOptions IllustrationOptions = CoverOptions;

    private const string ExportExtension = ".epub";

    /// <summary>The versions of the rules this app makes e-books with.</summary>
    private readonly string _rules = EbookRulesStamp.From(rules);

    public async Task<BookExport> ExportAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        // Read before composing: a change made while the e-book is being made leaves it outdated.
        var startedFrom = await versions.GetAsync(bookId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Book), bookId);
        var content = await contents.ComposeAsync(bookId, cancellationToken);
        var directory = Path.Combine(options.WorkDirectory, "export");
        Directory.CreateDirectory(directory);

        var coverPath = Path.Combine(directory, $"{Guid.NewGuid():N}.jpg");
        var epubPath = Path.Combine(directory, $"{Guid.NewGuid():N}{ExportExtension}");
        var illustrations = new List<EpubIllustration>();

        try
        {
            var hasCover = await TryRenderPageAsync(content.CoverPageId, coverPath, CoverOptions, cancellationToken);
            await RenderIllustrationsAsync(content, directory, illustrations, cancellationToken);
            var document = new EpubDocument(
                content.Book.Id,
                content.Book.Title,
                content.Book.Author,
                content.Book.Language,
                timeProvider.GetUtcNow(),
                hasCover ? coverPath : null,
                content.Sections,
                illustrations);

            await using (var output = File.Create(epubPath))
            {
                await writer.WriteAsync(document, output, cancellationToken);
            }

            string stored;

            await using (var finished = File.OpenRead(epubPath))
            {
                stored = await files.WriteFileAsync(bookId, BookFileKind.Export, bookId, ExportExtension, finished, cancellationToken);
            }

            await versions.MarkExportedAsync(bookId, startedFrom.ContentVersion, _rules, CancellationToken.None);

            var export = new BookExport(
                stored,
                ExportFileName.From(content.Book.Title),
                content.Sections.Count(section => section.ChapterId is not null),
                content.Sections.Sum(section => section.Paragraphs.Count(IsText)),
                hasCover,
                illustrations.Count);
            LogExported(bookId, export.ChapterCount, export.ParagraphCount, hasCover, export.IllustrationCount);

            return export;
        }
        finally
        {
            TryDelete(coverPath);
            TryDelete(epubPath);

            foreach (var illustration in illustrations)
            {
                TryDelete(illustration.ImagePath);
            }
        }
    }

    public async Task<EbookState> GetStateAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        if (files.FindFile(bookId, BookFileKind.Export, bookId) is null)
        {
            return EbookState.None;
        }

        var current = await versions.GetAsync(bookId, cancellationToken);

        if (current is not { IsExportCurrent: true })
        {
            return EbookState.Outdated;
        }

        return string.Equals(current.ExportedRules, _rules, StringComparison.Ordinal) ? EbookState.Current : EbookState.Improvable;
    }

    private static bool IsText(TextParagraph paragraph)
    {
        return paragraph.Kind != TextParagraphKind.Illustration;
    }

    /// <summary>Renders the picture of each illustration page in the text, one after the other, into the work directory.</summary>
    private async Task RenderIllustrationsAsync(
        BookContent content,
        string directory,
        List<EpubIllustration> illustrations,
        CancellationToken cancellationToken)
    {
        var pageIds = content.Sections
            .SelectMany(section => section.Paragraphs)
            .Where(paragraph => paragraph.Kind == TextParagraphKind.Illustration)
            .Select(paragraph => paragraph.PageId)
            .Distinct();

        foreach (var pageId in pageIds)
        {
            var path = Path.Combine(directory, $"{Guid.NewGuid():N}.jpg");
            var rendered = false;

            try
            {
                rendered = await TryRenderPageAsync(pageId, path, IllustrationOptions, cancellationToken);
            }
            finally
            {
                if (rendered)
                {
                    illustrations.Add(new EpubIllustration(pageId, path));
                }
                else
                {
                    TryDelete(path);
                }
            }
        }
    }

    private async Task<bool> TryRenderPageAsync(
        Guid? pageId,
        string path,
        PagePreparationOptions preparation,
        CancellationToken cancellationToken)
    {
        if (pageId is not { } page)
        {
            return false;
        }

        try
        {
            await using var output = File.Create(path);
            await images.PrepareAsync(page, output, preparation, cancellationToken);

            return true;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogPageFailed(exception, page);

            return false;
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
            // A leftover in the work directory, which lives in the cache.
        }
        catch (UnauthorizedAccessException)
        {
            // Same as above.
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Book {BookId} exported: {Chapters} chapters, {Paragraphs} paragraphs, cover {HasCover}, {Illustrations} illustrations.")]
    private partial void LogExported(Guid bookId, int chapters, int paragraphs, bool hasCover, int illustrations);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The page {PageId} could not be rendered; the e-book goes without its picture.")]
    private partial void LogPageFailed(Exception exception, Guid pageId);
}
