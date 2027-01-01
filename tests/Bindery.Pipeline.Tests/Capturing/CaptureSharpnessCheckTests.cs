using Bindery.Core.Imaging;
using Bindery.Core.Models;
using Bindery.Core.Splitting;
using Bindery.Core.Storage;
using Bindery.Pipeline.Capturing;
using Bindery.Pipeline.Tests.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;

namespace Bindery.Pipeline.Tests.Capturing;

public sealed class CaptureSharpnessCheckTests : IDisposable
{
    private readonly Guid _bookId = Guid.CreateVersion7();
    private readonly DirectoryBookFileStore _files = new();
    private readonly InMemoryCaptureSplitRepository _splits = new();
    private readonly FakeSharpnessMeter _meter = new();
    private readonly CaptureSharpnessCheck _check;

    public CaptureSharpnessCheckTests()
    {
        _check = new CaptureSharpnessCheck(_files, _splits, _meter, NullLogger<CaptureSharpnessCheck>.Instance);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        _files.Dispose();
    }

    [Fact]
    public async Task CheckAsync_MeasuresBothPagesOfADoublePageAlongItsSplitLine()
    {
        var capture = await StoreCaptureAsync(CaptureMode.DoublePage);
        await _splits.SetAsync(new CaptureSplit(capture.Id, 0.4, SplitSource.Detected, 0.7), Token);
        _meter.EdgeWidths.AddRange([2.1, 6.0]);

        var result = await _check.CheckAsync(capture, Token);

        var parts = Assert.Single(_meter.Calls).Parts;
        Assert.Equal([(0.0, 0.4), (0.4, 1.0)], parts.Select(part => (part.Left, part.Right)));
        Assert.Equal([PageSide.Left, PageSide.Right], result.Pages.Select(page => page.Side));
        Assert.Equal([PageSide.Right], result.BlurrySides);
        Assert.True(result.IsBlurry);
        Assert.Equal(capture.Id, result.CaptureId);
    }

    [Fact]
    public async Task CheckAsync_SplitsADoublePageWithoutALineInTheMiddle()
    {
        var capture = await StoreCaptureAsync(CaptureMode.DoublePage);

        await _check.CheckAsync(capture, Token);

        var parts = Assert.Single(_meter.Calls).Parts;
        Assert.Equal([(0.0, 0.5), (0.5, 1.0)], parts.Select(part => (part.Left, part.Right)));
    }

    [Fact]
    public async Task CheckAsync_MeasuresASinglePageAsAWhole()
    {
        var capture = await StoreCaptureAsync(CaptureMode.SinglePage);
        _meter.EdgeWidths.Add(2.0);

        var result = await _check.CheckAsync(capture, Token);

        Assert.Equal(HorizontalRange.Whole, Assert.Single(Assert.Single(_meter.Calls).Parts));
        Assert.Equal(PageSide.Single, Assert.Single(result.Pages).Side);
        Assert.False(result.IsBlurry);
    }

    [Fact]
    public async Task CheckAsync_PageThatCannotBeMeasuredIsNotBlurry()
    {
        var capture = await StoreCaptureAsync(CaptureMode.SinglePage);
        _meter.EdgeWidths.Add(null);

        var result = await _check.CheckAsync(capture, Token);

        Assert.False(result.IsBlurry);
        Assert.Empty(result.BlurrySides);
    }

    [Fact]
    public async Task CheckAsync_ReturnsNoPagesWhenThePhotoIsMissing()
    {
        var capture = new ScanCapture(Guid.CreateVersion7(), _bookId, 0, CaptureMode.DoublePage, DateTimeOffset.UnixEpoch);

        var result = await _check.CheckAsync(capture, Token);

        Assert.Empty(result.Pages);
        Assert.Empty(_meter.Calls);
    }

    [Fact]
    public async Task CheckAsync_ReturnsNoPagesWhenMeasuringFails()
    {
        var capture = await StoreCaptureAsync(CaptureMode.DoublePage);
        _meter.Failure = new InvalidDataException("unreadable");

        var result = await _check.CheckAsync(capture, Token);

        Assert.Empty(result.Pages);
        Assert.False(result.IsBlurry);
    }

    [Fact]
    public async Task CheckAsync_PassesCancellationOn()
    {
        var capture = await StoreCaptureAsync(CaptureMode.DoublePage);
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _check.CheckAsync(capture, cancelled.Token));
    }

    private async Task<ScanCapture> StoreCaptureAsync(CaptureMode mode)
    {
        var capture = new ScanCapture(Guid.CreateVersion7(), _bookId, 0, mode, DateTimeOffset.UnixEpoch);
        using var image = new MemoryStream([1, 2, 3]);
        await _files.WriteFileAsync(_bookId, BookFileKind.Capture, capture.Id, ".jpg", image, Token);

        return capture;
    }
}
