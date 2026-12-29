using System.Globalization;
using Bindery.Core.Imaging;
using Bindery.Core.Library;
using Bindery.Core.Models;
using Bindery.Core.Splitting;
using Bindery.Core.Storage;
using Bindery.Pipeline.Processing;
using Microsoft.Extensions.Logging;

namespace Bindery.Pipeline.Library;

/// <summary>
/// Cuts the cover page out of its photo's preview (left or right of the split line) and keeps the result in the
/// cache directory. The file name holds everything the picture depends on – photo, side and split line – so a
/// changed cover gets a new file and image caches never show an old one; older files of the book are removed.
/// </summary>
internal sealed partial class BookCoverThumbnails(
    IBookRepository books,
    IPageRepository pages,
    ICaptureRepository captures,
    ICaptureSplitRepository splits,
    IBookFileStore files,
    IThumbnailRenderer renderer,
    PageProcessingOptions options,
    ILogger<BookCoverThumbnails> logger) : IBookCoverThumbnails
{
    /// <summary>Longer edge of a cover preview in pixels; the library shows it at about 84 dp.</summary>
    public const int MaxEdge = 300;

    /// <summary>Used for a double page whose split line is missing.</summary>
    private const double MiddleSplit = 0.5;

    private const string Extension = ".jpg";

    private readonly string _directory = Path.Combine(options.WorkDirectory, "covers");

    public async Task<string?> GetAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        var cover = await FindCoverAsync(bookId, cancellationToken);

        if (cover is null || files.FindFile(bookId, BookFileKind.Thumbnail, cover.CaptureId) is not { } source)
        {
            return null;
        }

        var path = Path.Combine(_directory, cover.FileName(bookId));

        if (File.Exists(path))
        {
            return path;
        }

        try
        {
            await RenderAsync(source, cover.Range, path, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogCoverFailed(logger, exception, bookId);
            return null;
        }

        RemoveOthers(bookId, path);

        return path;
    }

    public void Remove(Guid bookId)
    {
        RemoveOthers(bookId, keep: null);
    }

    private async Task<CoverSource?> FindCoverAsync(Guid bookId, CancellationToken cancellationToken)
    {
        var book = await books.GetAsync(bookId, cancellationToken);

        if (book is null)
        {
            return null;
        }

        var bookPages = await pages.GetByBookAsync(bookId, cancellationToken);
        var page = bookPages.FirstOrDefault(candidate => candidate.Id == book.CoverPageId) ?? bookPages.FirstOrDefault();

        if (page is not null)
        {
            return new CoverSource(page.CaptureId, page.Side.ToString(), await GetRangeAsync(page, cancellationToken));
        }

        // Photos that are not split yet: the whole first photo.
        var bookCaptures = await captures.GetByBookAsync(bookId, cancellationToken);

        return bookCaptures.Count == 0
            ? null
            : new CoverSource(bookCaptures[0].Id, "Photo", HorizontalRange.Whole);
    }

    private async Task<HorizontalRange> GetRangeAsync(Page page, CancellationToken cancellationToken)
    {
        if (page.Side == PageSide.Single)
        {
            return HorizontalRange.Whole;
        }

        var split = await splits.GetAsync(page.CaptureId, cancellationToken);
        var splitX = Math.Clamp(split?.SplitX ?? MiddleSplit, 0.05, 0.95);

        return page.Side == PageSide.Left
            ? new HorizontalRange(0, splitX)
            : new HorizontalRange(splitX, 1);
    }

    private async Task RenderAsync(string source, HorizontalRange range, string path, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(_directory);
        var temporary = Path.Combine(_directory, $"{Guid.NewGuid():N}.tmp");

        try
        {
            await using (var stream = File.Create(temporary))
            {
                await renderer.RenderPartAsync(source, range, stream, MaxEdge, cancellationToken);
            }

            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    private void RemoveOthers(Guid bookId, string? keep)
    {
        if (!Directory.Exists(_directory))
        {
            return;
        }

        foreach (var file in Directory.EnumerateFiles(_directory, $"{bookId:N}-*{Extension}"))
        {
            if (file != keep)
            {
                TryDelete(file);
            }
        }
    }

    private void TryDelete(string file)
    {
        try
        {
            File.Delete(file);
        }
        catch (IOException exception)
        {
            LogRemoveFailed(logger, exception, file);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Creating the cover preview of book {BookId} failed.")]
    private static partial void LogCoverFailed(ILogger logger, Exception exception, Guid bookId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Removing the cover preview {File} failed.")]
    private static partial void LogRemoveFailed(ILogger logger, Exception exception, string file);

    /// <summary>Which photo, which part of it, and the name that tells this cover apart from others.</summary>
    private sealed record CoverSource(Guid CaptureId, string Part, HorizontalRange Range)
    {
        public string FileName(Guid bookId)
        {
            var left = (int)Math.Round(Range.Left * 1000);
            var right = (int)Math.Round(Range.Right * 1000);

            return string.Create(CultureInfo.InvariantCulture, $"{bookId:N}-{CaptureId:N}-{Part}-{left}-{right}{Extension}");
        }
    }
}
