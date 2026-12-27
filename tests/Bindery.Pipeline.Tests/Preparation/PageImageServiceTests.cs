using Bindery.Core.Imaging;
using Bindery.Core.Models;
using Bindery.Core.Splitting;
using Bindery.Core.Storage;
using Bindery.Pipeline.Preparation;
using Bindery.Pipeline.Processing;
using Bindery.Pipeline.Splitting;
using Bindery.Pipeline.Tests.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;

namespace Bindery.Pipeline.Tests.Preparation;

public sealed class PageImageServiceTests : IDisposable
{
    private readonly Guid _bookId = Guid.CreateVersion7();
    private readonly DirectoryBookFileStore _files = new();
    private readonly InMemoryCaptureSplitRepository _splits = new();
    private readonly InMemoryPageRepository _pages = new();
    private readonly FakeGutterDetector _detector = new();
    private readonly FakePagePreparer _preparer = new();
    private readonly InMemoryCaptureRepository _captures;
    private readonly PageImageService _service;

    public PageImageServiceTests()
    {
        _captures = new InMemoryCaptureRepository(_files);
        var splitter = new PageSplitService(_captures, _splits, _pages, _files, _detector, new ProcessingSignal(), TimeProvider.System, NullLogger<PageSplitService>.Instance);
        _service = new PageImageService(_pages, _captures, splitter, _files, _preparer);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        _files.Dispose();
    }

    [Fact]
    public async Task PrepareAsync_PreparesASinglePageWithoutSplit()
    {
        var capture = await AddCaptureAsync(CaptureMode.SinglePage);
        var page = await AddPagesAsync(capture, PageSide.Single);
        using var output = new MemoryStream();

        var prepared = await _service.PrepareAsync(page.Id, output, cancellationToken: Token);

        var request = Assert.Single(_preparer.Requests);
        Assert.Equal(_files.FindFile(_bookId, BookFileKind.Capture, capture.Id), request.ImagePath);
        Assert.Equal(PageSide.Single, request.Side);
        Assert.Null(request.SplitX);
        Assert.Same(PagePreparationOptions.ForRecognition, request.Options);
        Assert.Equal(new PixelSize(3, 4), prepared.Size);
        Assert.Equal(3, output.Length);
    }

    [Fact]
    public async Task PrepareAsync_PreparesOnePageAtATime()
    {
        var capture = await AddCaptureAsync(CaptureMode.SinglePage);
        var page = await AddPagesAsync(capture, PageSide.Single);
        using var first = new MemoryStream();
        using var second = new MemoryStream();
        _preparer.Gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var both = Task.WhenAll(
            _service.PrepareAsync(page.Id, first, cancellationToken: Token),
            _service.PrepareAsync(page.Id, second, cancellationToken: Token));
        await Task.Delay(50, Token);
        _preparer.Gate.SetResult();
        await both;

        Assert.Equal(1, _preparer.MaxRunning);
        Assert.Equal(2, _preparer.Requests.Count);
    }

    [Theory]
    [InlineData(PageSide.Left)]
    [InlineData(PageSide.Right)]
    public async Task PrepareAsync_CutsAHalfPageAtTheStoredSplit(PageSide side)
    {
        var capture = await AddCaptureAsync(CaptureMode.DoublePage);
        await _splits.SetAsync(new CaptureSplit(capture.Id, 0.37, SplitSource.Manual, null), Token);
        var page = await AddPagesAsync(capture, PageSide.Left, PageSide.Right, side);

        await _service.PrepareAsync(page.Id, Stream.Null, cancellationToken: Token);

        var request = Assert.Single(_preparer.Requests);
        Assert.Equal(side, request.Side);
        Assert.Equal(0.37, request.SplitX);
        Assert.Empty(_detector.AnalysedImages);
    }

    [Fact]
    public async Task PrepareAsync_DetectsAMissingSplitFirst()
    {
        var capture = await AddCaptureAsync(CaptureMode.DoublePage);
        var page = await AddPagesAsync(capture, PageSide.Left, PageSide.Right, PageSide.Right);

        await _service.PrepareAsync(page.Id, Stream.Null, cancellationToken: Token);

        Assert.Equal(0.48, Assert.Single(_preparer.Requests).SplitX);
        Assert.Equal(SplitSource.Detected, _splits.Splits[capture.Id].Source);
    }

    [Fact]
    public async Task PrepareAsync_PassesTheGivenOptions()
    {
        var capture = await AddCaptureAsync(CaptureMode.SinglePage);
        var page = await AddPagesAsync(capture, PageSide.Single);
        var options = PagePreparationOptions.ForRecognition with { Deskew = false };

        await _service.PrepareAsync(page.Id, Stream.Null, options, Token);

        Assert.Same(options, Assert.Single(_preparer.Requests).Options);
    }

    [Fact]
    public async Task PrepareAsync_ThrowsForAnUnknownPage()
    {
        var exception = await Assert.ThrowsAsync<EntityNotFoundException>(
            () => _service.PrepareAsync(Guid.CreateVersion7(), Stream.Null, cancellationToken: Token));

        Assert.Equal(nameof(Page), exception.EntityName);
    }

    [Fact]
    public async Task PrepareAsync_ThrowsWhenTheCaptureIsGone()
    {
        var capture = await AddCaptureAsync(CaptureMode.SinglePage);
        var page = await AddPagesAsync(capture, PageSide.Single);
        await _captures.DeleteAsync(capture.Id, Token);

        var exception = await Assert.ThrowsAsync<EntityNotFoundException>(
            () => _service.PrepareAsync(page.Id, Stream.Null, cancellationToken: Token));

        Assert.Equal(nameof(ScanCapture), exception.EntityName);
    }

    [Fact]
    public async Task PrepareAsync_ThrowsWhenTheImageIsMissing()
    {
        var capture = await AddCaptureAsync(CaptureMode.SinglePage);
        var page = await AddPagesAsync(capture, PageSide.Single);
        _files.DeleteFiles(_bookId, BookFileKind.Capture, capture.Id);

        await Assert.ThrowsAsync<FileNotFoundException>(() => _service.PrepareAsync(page.Id, Stream.Null, cancellationToken: Token));
        Assert.Empty(_preparer.Requests);
    }

    private async Task<ScanCapture> AddCaptureAsync(CaptureMode mode)
    {
        using var image = new MemoryStream([0xFF, 0xD8, 0xFF]);

        return await _captures.AppendAsync(_bookId, mode, image, Token);
    }

    /// <summary>Creates the capture's pages and returns the one on <paramref name="wanted"/> (the first if omitted).</summary>
    private async Task<Page> AddPagesAsync(ScanCapture capture, PageSide first, PageSide? second = null, PageSide? wanted = null)
    {
        PageSide[] sides = second is { } other ? [first, other] : [first];
        var pages = await _pages.SetPagesForCaptureAsync(capture.Id, sides, Token);

        return pages.Single(page => page.Side == (wanted ?? first));
    }
}
