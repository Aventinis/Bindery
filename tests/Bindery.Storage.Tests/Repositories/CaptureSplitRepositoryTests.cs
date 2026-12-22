using Bindery.Core.Models;
using Bindery.Core.Splitting;
using Bindery.Core.Storage;
using Bindery.Storage.Tests.Infrastructure;

namespace Bindery.Storage.Tests.Repositories;

public sealed class CaptureSplitRepositoryTests : IDisposable
{
    private readonly TestStorage _storage = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _storage.Dispose();

    [Fact]
    public async Task GetAsync_ReturnsNullForACaptureWithoutSplit()
    {
        var capture = await CreateCaptureAsync();

        Assert.Null(await _storage.Splits.GetAsync(capture.Id, Ct));
    }

    [Fact]
    public async Task SetAsync_StoresADetectedSplit()
    {
        var capture = await CreateCaptureAsync();
        var split = new CaptureSplit(capture.Id, 0.4875, SplitSource.Detected, 0.62);

        await _storage.Splits.SetAsync(split, Ct);

        Assert.Equal(split, await _storage.Splits.GetAsync(capture.Id, Ct));
    }

    [Fact]
    public async Task SetAsync_ReplacesAnExistingSplit()
    {
        var capture = await CreateCaptureAsync();
        await _storage.Splits.SetAsync(new CaptureSplit(capture.Id, 0.5, SplitSource.Detected, 0.1), Ct);
        var manual = new CaptureSplit(capture.Id, 0.43, SplitSource.Manual, null);

        await _storage.Splits.SetAsync(manual, Ct);

        Assert.Equal(manual, await _storage.Splits.GetAsync(capture.Id, Ct));
    }

    [Theory]
    [InlineData(-0.01, null)]
    [InlineData(1.01, null)]
    [InlineData(double.NaN, null)]
    [InlineData(0.5, 1.5)]
    public async Task SetAsync_RejectsValuesOutOfRange(double splitX, double? confidence)
    {
        var capture = await CreateCaptureAsync();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => _storage.Splits.SetAsync(new CaptureSplit(capture.Id, splitX, SplitSource.Detected, confidence), Ct));
    }

    [Fact]
    public async Task SetAsync_ThrowsForUnknownCaptures()
    {
        var split = new CaptureSplit(Guid.CreateVersion7(), 0.5, SplitSource.Manual, null);

        await Assert.ThrowsAsync<EntityNotFoundException>(() => _storage.Splits.SetAsync(split, Ct));
    }

    [Fact]
    public async Task DeletingTheCapture_DeletesItsSplit()
    {
        var capture = await CreateCaptureAsync();
        await _storage.Splits.SetAsync(new CaptureSplit(capture.Id, 0.5, SplitSource.Manual, null), Ct);

        await _storage.Captures.DeleteAsync(capture.Id, Ct);

        Assert.Null(await _storage.Splits.GetAsync(capture.Id, Ct));
    }

    [Fact]
    public async Task ChangingTheMode_KeepsTheSplit()
    {
        var capture = await CreateCaptureAsync();
        var split = new CaptureSplit(capture.Id, 0.47, SplitSource.Manual, null);
        await _storage.Splits.SetAsync(split, Ct);

        await _storage.Captures.SetModeAsync(capture.Id, CaptureMode.SinglePage, Ct);

        Assert.Equal(split, await _storage.Splits.GetAsync(capture.Id, Ct));
    }

    private async Task<ScanCapture> CreateCaptureAsync()
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);
        var captures = await TestData.AppendCapturesAsync(_storage, book.Id, 1, Ct);

        return captures[0];
    }
}
