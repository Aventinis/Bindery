using Bindery.Core.Imaging;
using Bindery.Core.Scanning;
using Bindery.Imaging.Sharpness;
using Bindery.Imaging.Tests.Infrastructure;
using SkiaSharp;

namespace Bindery.Imaging.Tests.Sharpness;

public sealed class SkiaSharpnessMeterTests : IDisposable
{
    private static readonly HorizontalRange[] _halves = [new(0, 0.5), new(0.5, 1)];

    private readonly TemporaryDirectory _directory = new();
    private readonly SkiaSharpnessMeter _meter = new();

    public void Dispose()
    {
        _directory.Dispose();
    }

    [Fact]
    public async Task MeasureAsync_FindsTheBlurredHalfOfADoublePage()
    {
        var path = WriteRightHalfBlurred(exifOrientation: null);

        var result = await _meter.MeasureAsync(path, _halves, TestContext.Current.CancellationToken);

        Assert.Equal(2, result.Count);
        Assert.True(result[0].EdgeWidth <= CaptureSharpness.MaxEdgeWidth);
        Assert.True(result[1].EdgeWidth > CaptureSharpness.MaxEdgeWidth);
    }

    [Fact]
    public async Task MeasureAsync_MeasuresTheUprightPhoto()
    {
        var path = WriteRightHalfBlurred(exifOrientation: 6);

        var result = await _meter.MeasureAsync(path, _halves, TestContext.Current.CancellationToken);

        Assert.True(result[0].EdgeWidth <= CaptureSharpness.MaxEdgeWidth);
        Assert.True(result[1].EdgeWidth > CaptureSharpness.MaxEdgeWidth);
    }

    [Fact]
    public async Task MeasureAsync_ReducesLargePhotosWithoutLosingSharpness()
    {
        var path = DoublePageImages.WriteJpeg(_directory.Path, new DoublePageSpec { Width = 3200, Height = 2200, TextScale = 2 });

        var result = await _meter.MeasureAsync(path, [HorizontalRange.Whole], TestContext.Current.CancellationToken);

        Assert.InRange(result.Single().EdgeWidth!.Value, 1.5, CaptureSharpness.MaxEdgeWidth);
    }

    [Fact]
    public async Task MeasureAsync_BlankPageOfASharpPhotoIsNotBlurry()
    {
        // Without text the edges of the paper decide, and they are as sharp as the photo.
        var path = DoublePageImages.WriteJpeg(_directory.Path, new DoublePageSpec { LeftPageBlank = true, ShadowDepth = 0 });

        var result = await _meter.MeasureAsync(path, [new HorizontalRange(0.1, 0.45)], TestContext.Current.CancellationToken);

        Assert.False(result.Single().EdgeWidth > CaptureSharpness.MaxEdgeWidth);
    }

    [Fact]
    public async Task MeasureAsync_ThrowsForAMissingFile()
    {
        var path = Path.Combine(_directory.Path, "missing.jpg");

        await Assert.ThrowsAsync<FileNotFoundException>(
            () => _meter.MeasureAsync(path, _halves, TestContext.Current.CancellationToken));
    }

    private string WriteRightHalfBlurred(ushort? exifOrientation)
    {
        using var sharp = DoublePageImages.Draw(new DoublePageSpec());
        using var blurred = BlurredImages.Blur(sharp, 3, 3, left: 0.5);

        if (exifOrientation is not { } orientation)
        {
            return TestImages.WriteJpeg(_directory.Path, blurred);
        }

        using var stored = DoublePageImages.ToStored(blurred, orientation);

        return TestImages.WriteJpeg(_directory.Path, stored, orientation);
    }
}
