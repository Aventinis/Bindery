using Bindery.Core.Models;
using Bindery.Core.Storage;
using Bindery.Pipeline.Capturing;
using Bindery.Pipeline.Processing;
using Bindery.Pipeline.Tests.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;

namespace Bindery.Pipeline.Tests.Capturing;

/// <summary>
/// New captures are split into pages right away, and a mode change splits them again.
/// </summary>
[Collection(CapturingCollection.Name)]
public sealed class CaptureServiceSplittingTests : IDisposable
{
    private readonly Guid _bookId = Guid.CreateVersion7();
    private readonly FakeScanCamera _camera = new();
    private readonly DirectoryBookFileStore _files = new();
    private readonly FakeThumbnailRenderer _renderer = new();
    private readonly FakePageSplitService _splitter = new();
    private readonly RecordingPageDecisionTransfer _decisions = new();
    private readonly ProcessingSignal _signal = new();
    private readonly InMemoryCaptureRepository _captures;
    private readonly CaptureService _service;

    public CaptureServiceSplittingTests()
    {
        _captures = new InMemoryCaptureRepository(_files);
        _service = new CaptureService(_camera, _captures, _files, _renderer, _splitter, _decisions, _signal, NullLogger<CaptureService>.Instance);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        _files.Dispose();
    }

    [Fact]
    public async Task CaptureAsync_WakesTheProcessingWorker()
    {
        await _service.CaptureAsync(_bookId, CaptureMode.DoublePage, Token);

        Assert.True(_signal.WaitAsync(Token).IsCompleted, "The worker was not woken.");
    }

    [Fact]
    public async Task CaptureAsync_WakesTheWorkerEvenIfSplittingFails()
    {
        _splitter.Failure = new InvalidDataException("unreadable");

        await _service.CaptureAsync(_bookId, CaptureMode.DoublePage, Token);

        Assert.True(_signal.WaitAsync(Token).IsCompleted, "The worker was not woken.");
    }

    [Fact]
    public async Task CaptureAsync_SplitsTheNewCapture()
    {
        var result = await _service.CaptureAsync(_bookId, CaptureMode.DoublePage, Token);

        Assert.Equal(result.Capture, Assert.Single(_splitter.SplitCaptures));
    }

    [Fact]
    public async Task CaptureAsync_KeepsTheCaptureWhenSplittingFails()
    {
        _splitter.Failure = new InvalidDataException("unreadable");

        var result = await _service.CaptureAsync(_bookId, CaptureMode.DoublePage, Token);

        Assert.Equal(result.Capture, Assert.Single(_captures.Captures));
        Assert.NotNull(result.ThumbnailPath);
    }

    [Fact]
    public async Task CaptureAsync_SplitsNothingWhenTheCameraFails()
    {
        _camera.Failure = new InvalidOperationException("camera closed");

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.CaptureAsync(_bookId, CaptureMode.DoublePage, Token));

        Assert.Empty(_splitter.SplitCaptures);
    }

    [Fact]
    public async Task InsertCaptureAsync_SplitsTheInsertedCapture()
    {
        await _service.CaptureAsync(_bookId, CaptureMode.DoublePage, Token);

        var inserted = await _service.InsertCaptureAsync(_bookId, 0, CaptureMode.SinglePage, Token);

        Assert.Equal(inserted.Capture, _splitter.SplitCaptures[^1]);
    }

    [Fact]
    public async Task ReplaceCaptureAsync_SplitsTheReplacement()
    {
        var old = await _service.CaptureAsync(_bookId, CaptureMode.DoublePage, Token);

        var replacement = await _service.ReplaceCaptureAsync(old.Capture.Id, CaptureMode.DoublePage, Token);

        Assert.Equal(replacement.Capture.Id, _splitter.SplitCaptures[^1].Id);
    }

    [Fact]
    public async Task SetModeAsync_ChangesTheModeAndSplitsAgain()
    {
        var capture = (await _service.CaptureAsync(_bookId, CaptureMode.DoublePage, Token)).Capture;

        await _service.SetModeAsync(capture.Id, CaptureMode.SinglePage, Token);

        Assert.Equal(CaptureMode.SinglePage, Assert.Single(_captures.Captures).Mode);
        Assert.Equal(capture with { Mode = CaptureMode.SinglePage }, _splitter.SplitCaptures[^1]);
    }

    [Fact]
    public async Task SetModeAsync_CarriesTheUsersDecisionsOverToTheNewPagesAfterSplitting()
    {
        var capture = (await _service.CaptureAsync(_bookId, CaptureMode.DoublePage, Token)).Capture;
        var splitsBeforeApply = -1;
        _decisions.BeforeApply = () => splitsBeforeApply = _splitter.SplitCaptures.Count;

        await _service.SetModeAsync(capture.Id, CaptureMode.SinglePage, Token);

        Assert.Equal([capture.Id], _decisions.ReadCaptures);
        Assert.Equal([(capture.Id, capture.Id)], _decisions.Applied);
        Assert.Equal(_splitter.SplitCaptures.Count, splitsBeforeApply);
    }

    [Fact]
    public async Task SetModeAsync_LeavesTheDecisionsAloneWhenTheModeStaysTheSame()
    {
        var capture = (await _service.CaptureAsync(_bookId, CaptureMode.DoublePage, Token)).Capture;

        await _service.SetModeAsync(capture.Id, CaptureMode.DoublePage, Token);

        Assert.Empty(_decisions.ReadCaptures);
        Assert.Empty(_decisions.Applied);
    }

    [Fact]
    public async Task SetModeAsync_KeepsTheModeChangeWhenSplittingFails()
    {
        var capture = (await _service.CaptureAsync(_bookId, CaptureMode.SinglePage, Token)).Capture;
        _splitter.Failure = new FileNotFoundException("missing");

        await _service.SetModeAsync(capture.Id, CaptureMode.DoublePage, Token);

        Assert.Equal(CaptureMode.DoublePage, Assert.Single(_captures.Captures).Mode);
    }

    [Fact]
    public async Task SetModeAsync_ThrowsForUnknownCaptures()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(
            () => _service.SetModeAsync(Guid.CreateVersion7(), CaptureMode.SinglePage, Token));
    }
}
