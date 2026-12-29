using Bindery.Core.Models;
using Bindery.Core.Storage;
using Bindery.Pipeline.Capturing;
using Bindery.Pipeline.Processing;
using Bindery.Pipeline.Tests.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;

namespace Bindery.Pipeline.Tests.Capturing;

[Collection(CapturingCollection.Name)]
public sealed class CaptureServiceTests : IDisposable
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

    public CaptureServiceTests()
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
    public async Task CaptureAsync_StoresPhotoAsCaptureWithThumbnail()
    {
        var result = await _service.CaptureAsync(_bookId, CaptureMode.DoublePage, Token);

        var stored = Assert.Single(_captures.Captures);
        Assert.Equal(stored, result.Capture);
        Assert.Equal(CaptureMode.DoublePage, stored.Mode);
        Assert.NotNull(_files.FindFile(_bookId, BookFileKind.Capture, stored.Id));
        Assert.Equal(_files.FindFile(_bookId, BookFileKind.Thumbnail, stored.Id), result.ThumbnailPath);
        Assert.Equal(FakeThumbnailRenderer.Content, await File.ReadAllBytesAsync(result.ThumbnailPath!, Token));
    }

    [Fact]
    public async Task CaptureAsync_RendersThumbnailFromStoredImageAndRemovesStagingFile()
    {
        var result = await _service.CaptureAsync(_bookId, CaptureMode.SinglePage, Token);

        var stagingPath = Assert.Single(_camera.CapturedPaths);
        Assert.False(File.Exists(stagingPath));
        Assert.Equal(_files.FindFile(_bookId, BookFileKind.Capture, result.Capture.Id), Assert.Single(_renderer.RenderedSources));
    }

    [Fact]
    public async Task CaptureAsync_KeepsCaptureWhenThumbnailFails()
    {
        _renderer.Failure = new InvalidDataException("broken");

        var result = await _service.CaptureAsync(_bookId, CaptureMode.DoublePage, Token);

        Assert.Null(result.ThumbnailPath);
        Assert.Single(_captures.Captures);
        Assert.NotNull(_files.FindFile(_bookId, BookFileKind.Capture, result.Capture.Id));
    }

    [Fact]
    public async Task CaptureAsync_StoresNothingWhenCameraFails()
    {
        _camera.Failure = new InvalidOperationException("camera closed");

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.CaptureAsync(_bookId, CaptureMode.DoublePage, Token));

        Assert.Empty(_captures.Captures);
        Assert.False(File.Exists(Assert.Single(_camera.CapturedPaths)));
    }

    [Fact]
    public async Task CaptureAsync_AppendsCapturesInOrder()
    {
        for (var i = 0; i < 3; i++)
        {
            await _service.CaptureAsync(_bookId, CaptureMode.DoublePage, Token);
        }

        Assert.Equal([0, 1, 2], _captures.Captures.Select(capture => capture.Position));
    }

    [Fact]
    public async Task GetSummaryAsync_CountsTwoPagesPerDoublePage()
    {
        await _service.CaptureAsync(_bookId, CaptureMode.SinglePage, Token);
        await _service.CaptureAsync(_bookId, CaptureMode.DoublePage, Token);
        await _service.CaptureAsync(_bookId, CaptureMode.DoublePage, Token);

        var summary = await _service.GetSummaryAsync(_bookId, recentCount: 10, Token);

        Assert.Equal(3, summary.CaptureCount);
        Assert.Equal(5, summary.PageCount);
    }

    [Fact]
    public async Task GetSummaryAsync_ReturnsLatestCapturesNewestLast()
    {
        for (var i = 0; i < 5; i++)
        {
            await _service.CaptureAsync(_bookId, CaptureMode.DoublePage, Token);
        }

        var summary = await _service.GetSummaryAsync(_bookId, recentCount: 2, Token);

        Assert.Equal([3, 4], summary.RecentCaptures.Select(recent => recent.Capture.Position));
    }

    [Fact]
    public async Task GetSummaryAsync_RecreatesMissingThumbnails()
    {
        var result = await _service.CaptureAsync(_bookId, CaptureMode.DoublePage, Token);
        _files.DeleteFiles(_bookId, BookFileKind.Thumbnail, result.Capture.Id);

        var summary = await _service.GetSummaryAsync(_bookId, recentCount: 1, Token);

        Assert.NotNull(Assert.Single(summary.RecentCaptures).ThumbnailPath);
        Assert.Equal(2, _renderer.RenderedSources.Count);
    }

    [Fact]
    public async Task GetSummaryAsync_ReusesExistingThumbnails()
    {
        await _service.CaptureAsync(_bookId, CaptureMode.DoublePage, Token);

        await _service.GetSummaryAsync(_bookId, recentCount: 1, Token);

        Assert.Single(_renderer.RenderedSources);
    }

    [Fact]
    public async Task GetSummaryAsync_IsEmptyForBookWithoutCaptures()
    {
        var summary = await _service.GetSummaryAsync(_bookId, recentCount: 10, Token);

        Assert.Equal(0, summary.CaptureCount);
        Assert.Equal(0, summary.PageCount);
        Assert.Empty(summary.RecentCaptures);
    }

    [Fact]
    public async Task DeleteLastCaptureAsync_RemovesOnlyTheLastCaptureWithItsFiles()
    {
        var first = await _service.CaptureAsync(_bookId, CaptureMode.DoublePage, Token);
        var last = await _service.CaptureAsync(_bookId, CaptureMode.DoublePage, Token);

        var deleted = await _service.DeleteLastCaptureAsync(_bookId, Token);

        Assert.True(deleted);
        Assert.Equal(first.Capture, Assert.Single(_captures.Captures));
        Assert.Null(_files.FindFile(_bookId, BookFileKind.Capture, last.Capture.Id));
        Assert.Null(_files.FindFile(_bookId, BookFileKind.Thumbnail, last.Capture.Id));
    }

    [Fact]
    public async Task DeleteLastCaptureAsync_ReturnsFalseWithoutCaptures()
    {
        Assert.False(await _service.DeleteLastCaptureAsync(_bookId, Token));
    }
}
