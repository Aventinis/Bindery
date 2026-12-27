using Bindery.Core.Models;
using Bindery.Core.Storage;
using Bindery.Pipeline.Capturing;
using Bindery.Pipeline.Processing;
using Bindery.Pipeline.Tests.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;

namespace Bindery.Pipeline.Tests.Capturing;

/// <summary>
/// Inserting forgotten pages, retaking captures, listing them for the page overview and cleaning up after
/// an interrupted photo.
/// </summary>
[Collection(CapturingCollection.Name)]
public sealed class CaptureServiceEditingTests : IDisposable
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

    public CaptureServiceEditingTests()
    {
        _captures = new InMemoryCaptureRepository(_files);
        _service = new CaptureService(_camera, _captures, _files, _renderer, _splitter, _decisions, _signal, NullLogger<CaptureService>.Instance);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        _files.Dispose();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    public async Task InsertCaptureAsync_PutsPhotoAtPositionAndShiftsLaterCaptures(int position)
    {
        var existing = await CaptureSeveralAsync(3);

        var inserted = await _service.InsertCaptureAsync(_bookId, position, CaptureMode.SinglePage, Token);

        var expected = existing.Select(capture => capture.Id).ToList();
        expected.Insert(position, inserted.Capture.Id);
        Assert.Equal(expected, _captures.Captures.Select(capture => capture.Id));
        Assert.Equal(position, inserted.Capture.Position);
        Assert.NotNull(inserted.ThumbnailPath);
    }

    [Fact]
    public async Task InsertCaptureAsync_RejectsNegativePosition()
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => _service.InsertCaptureAsync(_bookId, -1, CaptureMode.DoublePage, Token));

        Assert.Empty(_camera.CapturedPaths);
    }

    [Fact]
    public async Task ReplaceCaptureAsync_KeepsPositionAndRemovesOldPhoto()
    {
        var existing = await CaptureSeveralAsync(3);
        var old = existing[1];

        var replacement = await _service.ReplaceCaptureAsync(old.Id, CaptureMode.SinglePage, Token);

        Assert.Equal([existing[0].Id, replacement.Capture.Id, existing[2].Id], _captures.Captures.Select(capture => capture.Id));
        Assert.Equal(1, replacement.Capture.Position);
        Assert.Equal(CaptureMode.SinglePage, replacement.Capture.Mode);
        Assert.Null(_files.FindFile(_bookId, BookFileKind.Capture, old.Id));
        Assert.Null(_files.FindFile(_bookId, BookFileKind.Thumbnail, old.Id));
    }

    [Fact]
    public async Task ReplaceCaptureAsync_CarriesTheUsersDecisionsOverBeforeDeletingTheOldPhoto()
    {
        var old = (await CaptureSeveralAsync(1))[0];
        var oldExistedOnApply = false;
        _decisions.BeforeApply = () => oldExistedOnApply = _captures.Captures.Any(capture => capture.Id == old.Id);

        var replacement = await _service.ReplaceCaptureAsync(old.Id, CaptureMode.DoublePage, Token);

        Assert.Equal([old.Id], _decisions.ReadCaptures);
        Assert.Equal([(old.Id, replacement.Capture.Id)], _decisions.Applied);
        Assert.True(oldExistedOnApply);
    }

    [Fact]
    public async Task ReplaceCaptureAsync_KeepsOldPhotoWhenCameraFails()
    {
        var existing = await CaptureSeveralAsync(2);
        _camera.Failure = new InvalidOperationException("camera closed");

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.ReplaceCaptureAsync(existing[0].Id, CaptureMode.DoublePage, Token));

        Assert.Equal(existing.Select(capture => capture.Id), _captures.Captures.Select(capture => capture.Id));
        Assert.NotNull(_files.FindFile(_bookId, BookFileKind.Capture, existing[0].Id));
    }

    [Fact]
    public async Task ReplaceCaptureAsync_ThrowsForUnknownCapture()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(
            () => _service.ReplaceCaptureAsync(Guid.CreateVersion7(), CaptureMode.DoublePage, Token));
    }

    [Fact]
    public async Task GetCapturesAsync_ReturnsAllCapturesWithExistingPreviewsOnly()
    {
        var existing = await CaptureSeveralAsync(3);
        _files.DeleteFiles(_bookId, BookFileKind.Thumbnail, existing[1].Id);

        var result = await _service.GetCapturesAsync(_bookId, Token);

        Assert.Equal(existing.Select(capture => capture.Id), result.Select(item => item.Capture.Id));
        Assert.NotNull(result[0].ThumbnailPath);
        Assert.Null(result[1].ThumbnailPath);
        Assert.Equal(3, _renderer.RenderedSources.Count);
    }

    [Fact]
    public async Task EnsureThumbnailAsync_CreatesMissingPreview()
    {
        var existing = await CaptureSeveralAsync(1);
        _files.DeleteFiles(_bookId, BookFileKind.Thumbnail, existing[0].Id);

        var path = await _service.EnsureThumbnailAsync(existing[0], Token);

        Assert.Equal(_files.FindFile(_bookId, BookFileKind.Thumbnail, existing[0].Id), path);
    }

    [Fact]
    public async Task FirstPhoto_RemovesStagingFilesOfAnInterruptedProcess()
    {
        var stale = Path.Combine(Path.GetTempPath(), $"{CaptureService.StagingFilePrefix}stale-{Guid.NewGuid():N}.jpg");
        await File.WriteAllBytesAsync(stale, [0xFF, 0xD8], Token);

        await _service.CaptureAsync(_bookId, CaptureMode.DoublePage, Token);

        Assert.False(File.Exists(stale));
    }

    private async Task<IReadOnlyList<ScanCapture>> CaptureSeveralAsync(int count)
    {
        var result = new List<ScanCapture>(count);

        for (var index = 0; index < count; index++)
        {
            result.Add((await _service.CaptureAsync(_bookId, CaptureMode.DoublePage, Token)).Capture);
        }

        return result;
    }
}
