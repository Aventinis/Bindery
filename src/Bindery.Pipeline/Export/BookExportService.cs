using Bindery.Core.Export;
using Bindery.Core.Imaging;
using Bindery.Core.Models;
using Bindery.Core.Preparation;
using Bindery.Core.Storage;
using Bindery.Core.Text;
using Bindery.Pipeline.Pictures;
using Bindery.Pipeline.Processing;
using Microsoft.Extensions.Logging;

namespace Bindery.Pipeline.Export;

/// <inheritdoc cref="IBookExportService"/>
/// <remarks>
/// The cover is the cover page prepared like for recognition – cut to the page and straightened – but in colour
/// and smaller; so is the picture of every illustration page in the text, one at a time, and every picture within a
/// text page (#92) is cut from its page prepared the same way. A picture across a double page (#102) is cut once from
/// the capture's photo, both halves joined at the fold, whether its pages are text or illustration pages (#103); if that
/// fails, its left half – or its whole left illustration page – is shown alone. Cover, pictures
/// and e-book
/// are written to temporary files in the work directory first; the finished e-book is then stored in the book's
/// export folder in one move (<see cref="IBookFileStore.WriteFileAsync"/>), so an interrupted export never leaves a
/// partial e-book. A cover or picture that cannot be rendered is left out.
/// </remarks>
internal sealed partial class BookExportService(
    IBookContentService contents,
    IPageImageService images,
    IPagePictureRepository pictures,
    IPictureSpreadFinder spreads,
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
        var bookSpreads = await spreads.FindAsync(bookId, cancellationToken);
        var directory = Path.Combine(options.WorkDirectory, "export");
        Directory.CreateDirectory(directory);

        var coverPath = Path.Combine(directory, $"{Guid.NewGuid():N}.jpg");
        var epubPath = Path.Combine(directory, $"{Guid.NewGuid():N}{ExportExtension}");
        var illustrations = new List<EpubIllustration>();

        try
        {
            var hasCover = await TryRenderPageAsync(content.CoverPageId, coverPath, CoverOptions, cancellationToken);
            await RenderIllustrationsAsync(content, bookSpreads, directory, illustrations, cancellationToken);
            await RenderPicturesAsync(content, bookSpreads, directory, illustrations, cancellationToken);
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

    /// <summary>
    /// Renders the picture of each illustration page in the text, one after the other, into the work directory. An
    /// illustration page that holds the left half of a picture across a double page (#103) shows the joined picture,
    /// or the whole page if joining fails.
    /// </summary>
    private async Task RenderIllustrationsAsync(
        BookContent content,
        IReadOnlyList<PictureSpread> bookSpreads,
        string directory,
        List<EpubIllustration> illustrations,
        CancellationToken cancellationToken)
    {
        var pageIds = Illustrations(content)
            .Where(paragraph => paragraph.PictureId is null)
            .Select(paragraph => paragraph.PageId)
            .Distinct();
        var spreadsByLeftPage = LargestByLeftPage(bookSpreads);

        foreach (var pageId in pageIds)
        {
            var illustration = new EpubIllustration(pageId, NewImagePath(directory));

            if (spreadsByLeftPage.TryGetValue(pageId, out var spread)
                && await TryRenderSpreadAsync(spread, illustration.ImagePath, cancellationToken))
            {
                illustrations.Add(illustration);

                continue;
            }

            await RenderIllustrationAsync(illustration, IllustrationOptions, illustrations, cancellationToken);
        }
    }

    /// <summary>For each left page, the picture across the double page with the largest left half.</summary>
    private static Dictionary<Guid, PictureSpread> LargestByLeftPage(IReadOnlyList<PictureSpread> bookSpreads)
    {
        return bookSpreads
            .GroupBy(spread => spread.Left.PageId)
            .ToDictionary(group => group.Key, group => group.MaxBy(Area)!);
    }

    private static double Area(PictureSpread spread)
    {
        return spread.Left.Region.Width * spread.Left.Region.Height;
    }

    /// <summary>Cuts each picture within a text page that the text places from its page, one after the other.</summary>
    private async Task RenderPicturesAsync(
        BookContent content,
        IReadOnlyList<PictureSpread> bookSpreads,
        string directory,
        List<EpubIllustration> illustrations,
        CancellationToken cancellationToken)
    {
        var placed = Illustrations(content)
            .Where(paragraph => paragraph.PictureId is not null)
            .DistinctBy(paragraph => paragraph.PictureId)
            .ToList();

        if (placed.Count == 0)
        {
            return;
        }

        var bookPictures = await pictures.GetForBookAsync(content.Book.Id, cancellationToken);
        var regions = bookPictures.ToDictionary(picture => picture.Id, picture => picture.Region);
        var spreadsByLeftHalf = bookSpreads.ToDictionary(spread => spread.Left.Id);

        foreach (var paragraph in placed)
        {
            if (paragraph.PictureId is not { } pictureId || !regions.TryGetValue(pictureId, out var region))
            {
                continue;
            }

            var illustration = new EpubIllustration(paragraph.PageId, NewImagePath(directory), pictureId);

            if (spreadsByLeftHalf.TryGetValue(pictureId, out var spread)
                && await TryRenderSpreadAsync(spread, illustration.ImagePath, cancellationToken))
            {
                illustrations.Add(illustration);

                continue;
            }

            var options = IllustrationOptions with { Region = region };
            await RenderIllustrationAsync(illustration, options, illustrations, cancellationToken);
        }
    }

    /// <summary>Cuts a picture across a double page (#102) from its capture as one image; false if that fails.</summary>
    private async Task<bool> TryRenderSpreadAsync(PictureSpread spread, string path, CancellationToken cancellationToken)
    {
        try
        {
            await using var output = File.Create(path);
            await images.PrepareSpreadAsync(spread.Left, spread.Right, output, IllustrationOptions, cancellationToken);

            return true;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogSpreadFailed(exception, spread.Left.PageId);

            return false;
        }
    }

    /// <summary>Renders one picture to its file and lists it, or deletes what was written if that fails.</summary>
    private async Task RenderIllustrationAsync(
        EpubIllustration illustration,
        PagePreparationOptions preparation,
        List<EpubIllustration> illustrations,
        CancellationToken cancellationToken)
    {
        var rendered = false;

        try
        {
            rendered = await TryRenderPageAsync(illustration.PageId, illustration.ImagePath, preparation, cancellationToken);
        }
        finally
        {
            if (rendered)
            {
                illustrations.Add(illustration);
            }
            else
            {
                TryDelete(illustration.ImagePath);
            }
        }
    }

    private static IEnumerable<TextParagraph> Illustrations(BookContent content)
    {
        return content.Sections
            .SelectMany(section => section.Paragraphs)
            .Where(paragraph => paragraph.Kind == TextParagraphKind.Illustration);
    }

    private static string NewImagePath(string directory)
    {
        return Path.Combine(directory, $"{Guid.NewGuid():N}.jpg");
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

    [LoggerMessage(Level = LogLevel.Warning, Message = "The picture across the double page of page {PageId} could not be joined; the e-book shows its left half only.")]
    private partial void LogSpreadFailed(Exception exception, Guid pageId);
}
