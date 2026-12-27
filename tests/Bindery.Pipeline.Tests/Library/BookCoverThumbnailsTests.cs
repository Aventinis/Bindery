using Bindery.Core.Imaging;
using Bindery.Core.Models;
using Bindery.Core.Splitting;
using Bindery.Core.Storage;
using Bindery.Pipeline.Library;
using Bindery.Pipeline.Processing;
using Bindery.Pipeline.Tests.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;

namespace Bindery.Pipeline.Tests.Library;

public sealed class BookCoverThumbnailsTests : IDisposable
{
    private readonly DirectoryBookFileStore _files = new();
    private readonly InMemoryBookRepository _books = new();
    private readonly InMemoryCaptureRepository _captures;
    private readonly InMemoryPageRepository _pages;
    private readonly InMemoryCaptureSplitRepository _splits = new();
    private readonly FakeThumbnailRenderer _renderer = new();
    private readonly BookCoverThumbnails _covers;
    private readonly Guid _bookId = Guid.CreateVersion7();

    public BookCoverThumbnailsTests()
    {
        _captures = new InMemoryCaptureRepository(_files);
        _pages = new InMemoryPageRepository(_captures);
        _covers = new BookCoverThumbnails(
            _books,
            _pages,
            _captures,
            _splits,
            _files,
            _renderer,
            new PageProcessingOptions(Path.Combine(_files.Root, "work")),
            NullLogger<BookCoverThumbnails>.Instance);
        _books.Add(_bookId);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private string CoverDirectory => Path.Combine(_files.Root, "work", "covers");

    public void Dispose()
    {
        _files.Dispose();
    }

    [Fact]
    public async Task GetAsync_ReturnsNothingForABookWithoutPhotos()
    {
        Assert.Null(await _covers.GetAsync(_bookId, Ct));
        Assert.Null(await _covers.GetAsync(Guid.CreateVersion7(), Ct));
        Assert.Empty(_renderer.RenderedSources);
    }

    [Fact]
    public async Task GetAsync_UsesTheWholeFirstPhotoBeforeItIsSplit()
    {
        var capture = await AddCaptureAsync(CaptureMode.DoublePage);

        var path = await _covers.GetAsync(_bookId, Ct);

        Assert.NotNull(path);
        Assert.Equal(FakeThumbnailRenderer.Content, await File.ReadAllBytesAsync(path, Ct));
        Assert.Equal(ThumbnailOf(capture), Assert.Single(_renderer.RenderedSources));
        Assert.Equal(HorizontalRange.Whole, Assert.Single(_renderer.RenderedRanges));
    }

    [Fact]
    public async Task GetAsync_CutsTheFirstPageLeftOfTheSplitLine()
    {
        var capture = await AddCaptureAsync(CaptureMode.DoublePage, PageSide.Left, PageSide.Right);
        await _splits.SetAsync(new CaptureSplit(capture.Id, 0.46, SplitSource.Detected, 0.8), Ct);

        await _covers.GetAsync(_bookId, Ct);

        Assert.Equal(new HorizontalRange(0, 0.46), Assert.Single(_renderer.RenderedRanges));
    }

    [Fact]
    public async Task GetAsync_CutsTheChosenCoverPage()
    {
        await AddCaptureAsync(CaptureMode.DoublePage, PageSide.Left, PageSide.Right);
        var second = await AddCaptureAsync(CaptureMode.DoublePage, PageSide.Left, PageSide.Right);
        await _splits.SetAsync(new CaptureSplit(second.Id, 0.52, SplitSource.Manual, null), Ct);
        await ChooseCoverAsync(second.Id, PageSide.Right);

        await _covers.GetAsync(_bookId, Ct);

        Assert.Equal(ThumbnailOf(second), Assert.Single(_renderer.RenderedSources));
        Assert.Equal(new HorizontalRange(0.52, 1), Assert.Single(_renderer.RenderedRanges));
    }

    [Fact]
    public async Task GetAsync_UsesTheWholePhotoOfASinglePage()
    {
        await AddCaptureAsync(CaptureMode.SinglePage, PageSide.Single);

        await _covers.GetAsync(_bookId, Ct);

        Assert.Equal(HorizontalRange.Whole, Assert.Single(_renderer.RenderedRanges));
    }

    [Fact]
    public async Task GetAsync_SplitsInTheMiddleWithoutASplitLine()
    {
        await AddCaptureAsync(CaptureMode.DoublePage, PageSide.Left, PageSide.Right);

        await _covers.GetAsync(_bookId, Ct);

        Assert.Equal(new HorizontalRange(0, 0.5), Assert.Single(_renderer.RenderedRanges));
    }

    [Fact]
    public async Task GetAsync_ReusesTheCachedPreview()
    {
        await AddCaptureAsync(CaptureMode.SinglePage, PageSide.Single);

        var first = await _covers.GetAsync(_bookId, Ct);
        var second = await _covers.GetAsync(_bookId, Ct);

        Assert.Equal(first, second);
        Assert.Single(_renderer.RenderedSources);
    }

    [Fact]
    public async Task GetAsync_CreatesANewFileWhenTheSplitLineMovesAndRemovesTheOldOne()
    {
        var capture = await AddCaptureAsync(CaptureMode.DoublePage, PageSide.Left, PageSide.Right);
        await _splits.SetAsync(new CaptureSplit(capture.Id, 0.5, SplitSource.Detected, 0.8), Ct);
        var before = await _covers.GetAsync(_bookId, Ct);

        await _splits.SetAsync(new CaptureSplit(capture.Id, 0.44, SplitSource.Manual, null), Ct);
        var after = await _covers.GetAsync(_bookId, Ct);

        Assert.NotEqual(before, after);
        Assert.False(File.Exists(before));
        Assert.True(File.Exists(after));
    }

    [Fact]
    public async Task GetAsync_ReturnsNothingWithoutThePhotosPreview()
    {
        var capture = await AddCaptureAsync(CaptureMode.SinglePage, PageSide.Single);
        _files.DeleteFiles(_bookId, BookFileKind.Thumbnail, capture.Id);

        Assert.Null(await _covers.GetAsync(_bookId, Ct));
        Assert.Empty(_renderer.RenderedSources);
    }

    [Fact]
    public async Task GetAsync_ReturnsNothingWhenRenderingFailsAndLeavesNoFile()
    {
        await AddCaptureAsync(CaptureMode.SinglePage, PageSide.Single);
        _renderer.Failure = new InvalidDataException("broken");

        Assert.Null(await _covers.GetAsync(_bookId, Ct));
        Assert.Empty(Directory.EnumerateFiles(CoverDirectory));
    }

    [Fact]
    public async Task Remove_DeletesOnlyThePreviewsOfTheBook()
    {
        await AddCaptureAsync(CaptureMode.SinglePage, PageSide.Single);
        var otherBook = _books.Add(Guid.CreateVersion7()).Id;
        await AddCaptureAsync(CaptureMode.SinglePage, otherBook, PageSide.Single);
        var removed = await _covers.GetAsync(_bookId, Ct);
        var kept = await _covers.GetAsync(otherBook, Ct);

        _covers.Remove(_bookId);

        Assert.False(File.Exists(removed));
        Assert.True(File.Exists(kept));
    }

    [Fact]
    public void Remove_IgnoresAMissingCache()
    {
        _covers.Remove(_bookId);

        Assert.False(Directory.Exists(CoverDirectory));
    }

    private Task<ScanCapture> AddCaptureAsync(CaptureMode mode, params PageSide[] sides)
    {
        return AddCaptureAsync(mode, _bookId, sides);
    }

    private async Task<ScanCapture> AddCaptureAsync(CaptureMode mode, Guid bookId, params PageSide[] sides)
    {
        using var image = new MemoryStream([1, 2, 3]);
        var capture = await _captures.AppendAsync(bookId, mode, image, Ct);

        using var thumbnail = new MemoryStream([4, 5, 6]);
        await _files.WriteFileAsync(bookId, BookFileKind.Thumbnail, capture.Id, ".jpg", thumbnail, Ct);

        if (sides.Length > 0)
        {
            await _pages.SetPagesForCaptureAsync(capture.Id, sides, Ct);
        }

        return capture;
    }

    private async Task ChooseCoverAsync(Guid captureId, PageSide side)
    {
        var page = (await _pages.GetByCaptureAsync(captureId, Ct)).Single(candidate => candidate.Side == side);
        var book = (await _books.GetAsync(_bookId, Ct))!;
        await _books.UpdateAsync(book with { CoverPageId = page.Id }, Ct);
    }

    private string ThumbnailOf(ScanCapture capture)
    {
        return _files.GetFilePath(capture.BookId, BookFileKind.Thumbnail, capture.Id, ".jpg");
    }
}
