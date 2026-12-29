using Bindery.Core.Models;
using Bindery.Core.Splitting;
using Bindery.Core.Storage;
using Bindery.Pipeline.Processing;
using Bindery.Pipeline.Splitting;
using Bindery.Pipeline.Tests.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;

namespace Bindery.Pipeline.Tests.Splitting;

public sealed class PageSplitServiceTests : IDisposable
{
    private readonly Guid _bookId = Guid.CreateVersion7();
    private readonly DirectoryBookFileStore _files = new();
    private readonly InMemoryCaptureSplitRepository _splits = new();
    private readonly InMemoryPageRepository _pages = new();
    private readonly FakeGutterDetector _detector = new();
    private readonly ProcessingSignal _signal = new();
    private readonly InMemoryCaptureRepository _captures;
    private readonly PageSplitService _service;

    public PageSplitServiceTests()
    {
        _captures = new InMemoryCaptureRepository(_files);
        _service = new PageSplitService(_captures, _splits, _pages, _files, _detector, _signal, TimeProvider.System, NullLogger<PageSplitService>.Instance);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        _files.Dispose();
    }

    [Fact]
    public async Task SetManualSplitAsync_WakesTheProcessingWorker()
    {
        var capture = await AddCaptureAsync(CaptureMode.DoublePage);

        await _service.SetManualSplitAsync(capture.Id, 0.4, Token);

        Assert.True(_signal.WaitAsync(Token).IsCompleted, "The worker was not woken.");
    }

    [Fact]
    public async Task EnsurePagesAsync_DetectsOnceWhenCalledConcurrently()
    {
        var capture = await AddCaptureAsync(CaptureMode.DoublePage);
        _detector.Delay = TimeSpan.FromMilliseconds(50);

        await Task.WhenAll(_service.EnsurePagesAsync(capture, Token), _service.EnsurePagesAsync(capture, Token));

        Assert.Single(_detector.AnalysedImages);
        Assert.Equal(1, _pages.SetPagesCalls);
    }

    [Fact]
    public async Task EnsurePagesAsync_GivesASinglePageCaptureOnePageWithoutDetection()
    {
        var capture = await AddCaptureAsync(CaptureMode.SinglePage);

        var split = await _service.EnsurePagesAsync(capture, Token);

        Assert.Null(split);
        Assert.Equal([PageSide.Single], await SidesAsync(capture));
        Assert.Empty(_detector.AnalysedImages);
    }

    [Fact]
    public async Task EnsurePagesAsync_DetectsTheGutterOfADoublePageAndCreatesBothPages()
    {
        var capture = await AddCaptureAsync(CaptureMode.DoublePage);

        var split = await _service.EnsurePagesAsync(capture, Token);

        Assert.Equal(new CaptureSplit(capture.Id, 0.48, SplitSource.Detected, 0.7), split);
        Assert.Equal(split, _splits.Splits[capture.Id]);
        Assert.Equal([PageSide.Left, PageSide.Right], await SidesAsync(capture));
        Assert.Equal(_files.FindFile(_bookId, BookFileKind.Capture, capture.Id), Assert.Single(_detector.AnalysedImages));
    }

    [Fact]
    public async Task EnsurePagesAsync_DoesNothingWhenEverythingExists()
    {
        var capture = await AddCaptureAsync(CaptureMode.DoublePage);
        await _service.EnsurePagesAsync(capture, Token);
        var pagesBefore = await _pages.GetByCaptureAsync(capture.Id, Token);

        await _service.EnsurePagesAsync(capture, Token);

        Assert.Single(_detector.AnalysedImages);
        Assert.Equal(1, _pages.SetPagesCalls);
        Assert.Equal(pagesBefore, await _pages.GetByCaptureAsync(capture.Id, Token));
    }

    [Fact]
    public async Task EnsurePagesAsync_KeepsAManualSplit()
    {
        var capture = await AddCaptureAsync(CaptureMode.DoublePage);
        var manual = new CaptureSplit(capture.Id, 0.3, SplitSource.Manual, null);
        await _splits.SetAsync(manual, Token);

        var split = await _service.EnsurePagesAsync(capture, Token);

        Assert.Equal(manual, split);
        Assert.Empty(_detector.AnalysedImages);
        Assert.Equal([PageSide.Left, PageSide.Right], await SidesAsync(capture));
    }

    [Fact]
    public async Task EnsurePagesAsync_ReplacesPagesThatNoLongerMatchTheMode()
    {
        var capture = await AddCaptureAsync(CaptureMode.DoublePage);
        await _service.EnsurePagesAsync(capture, Token);

        await _service.EnsurePagesAsync(capture with { Mode = CaptureMode.SinglePage }, Token);

        Assert.Equal([PageSide.Single], await SidesAsync(capture));
    }

    [Fact]
    public async Task EnsurePagesAsync_LeavesThePagesAloneWhenDetectionFails()
    {
        var capture = await AddCaptureAsync(CaptureMode.DoublePage);
        _detector.Failure = new InvalidDataException("unreadable");

        await Assert.ThrowsAsync<InvalidDataException>(() => _service.EnsurePagesAsync(capture, Token));

        Assert.Empty(await _pages.GetByCaptureAsync(capture.Id, Token));
        Assert.Empty(_splits.Splits);
    }

    [Fact]
    public async Task EnsurePagesAsync_ThrowsWhenTheImageIsMissing()
    {
        var capture = await AddCaptureAsync(CaptureMode.DoublePage);
        _files.DeleteFiles(_bookId, BookFileKind.Capture, capture.Id);

        await Assert.ThrowsAsync<FileNotFoundException>(() => _service.EnsurePagesAsync(capture, Token));
    }

    [Fact]
    public async Task SetManualSplitAsync_StoresTheLineAndMarksThePagesForProcessing()
    {
        var capture = await AddCaptureAsync(CaptureMode.DoublePage);
        await _service.EnsurePagesAsync(capture, Token);
        var left = (await _pages.GetByCaptureAsync(capture.Id, Token))[0];
        await _pages.UpdateProcessingStateAsync(left.Id, PageProcessingState.Completed, cancellationToken: Token);

        var split = await _service.SetManualSplitAsync(capture.Id, 0.55, Token);

        Assert.Equal(new CaptureSplit(capture.Id, 0.55, SplitSource.Manual, null), split);
        Assert.Equal(split, _splits.Splits[capture.Id]);
        var pages = await _pages.GetByCaptureAsync(capture.Id, Token);
        Assert.Equal(left.Id, pages[0].Id);
        Assert.All(pages, page => Assert.Equal(PageProcessingState.Pending, page.ProcessingState));
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(1.0)]
    [InlineData(-0.2)]
    [InlineData(double.NaN)]
    public async Task SetManualSplitAsync_RejectsPositionsOutsideTheImage(double splitX)
    {
        var capture = await AddCaptureAsync(CaptureMode.DoublePage);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _service.SetManualSplitAsync(capture.Id, splitX, Token));
    }

    [Fact]
    public async Task SetManualSplitAsync_ThrowsForUnknownCaptures()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(() => _service.SetManualSplitAsync(Guid.CreateVersion7(), 0.5, Token));
    }

    [Fact]
    public async Task RedetectAsync_ReplacesAManualLine()
    {
        var capture = await AddCaptureAsync(CaptureMode.DoublePage);
        await _service.SetManualSplitAsync(capture.Id, 0.3, Token);
        _detector.Result = new(0.51, 0.4);

        var split = await _service.RedetectAsync(capture.Id, Token);

        Assert.Equal(new CaptureSplit(capture.Id, 0.51, SplitSource.Detected, 0.4), split);
        Assert.Equal(split, _splits.Splits[capture.Id]);
        Assert.Equal([PageSide.Left, PageSide.Right], await SidesAsync(capture));
    }

    [Fact]
    public async Task GetSplitAsync_ReturnsNullBeforeTheCaptureIsSplit()
    {
        var capture = await AddCaptureAsync(CaptureMode.DoublePage);

        Assert.Null(await _service.GetSplitAsync(capture.Id, Token));
    }

    private async Task<ScanCapture> AddCaptureAsync(CaptureMode mode)
    {
        using var image = new MemoryStream([0xFF, 0xD8, 0xFF]);

        return await _captures.AppendAsync(_bookId, mode, image, Token);
    }

    private async Task<PageSide[]> SidesAsync(ScanCapture capture)
    {
        var pages = await _pages.GetByCaptureAsync(capture.Id, Token);

        return [.. pages.Select(page => page.Side)];
    }
}
