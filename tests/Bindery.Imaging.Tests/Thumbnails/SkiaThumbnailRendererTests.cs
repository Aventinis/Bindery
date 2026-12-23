using Bindery.Core.Imaging;
using Bindery.Imaging.Tests.Infrastructure;
using Bindery.Imaging.Thumbnails;

namespace Bindery.Imaging.Tests.Thumbnails;

public sealed class SkiaThumbnailRendererTests : IDisposable
{
    private readonly TemporaryDirectory _directory = new();
    private readonly SkiaThumbnailRenderer _renderer = new();

    public void Dispose()
    {
        _directory.Dispose();
    }

    [Fact]
    public async Task RenderAsync_ScalesLongerEdgeToMaximumAndKeepsAspectRatio()
    {
        var source = TestImages.WriteJpeg(_directory.Path, 1600, 1200);

        using var thumbnail = TestImages.Decode(await RenderAsync(source, maxEdge: 400));

        Assert.Equal(400, thumbnail.Width);
        Assert.Equal(300, thumbnail.Height);
    }

    [Fact]
    public async Task RenderAsync_DoesNotEnlargeSmallImages()
    {
        var source = TestImages.WriteJpeg(_directory.Path, 120, 80);

        using var thumbnail = TestImages.Decode(await RenderAsync(source, maxEdge: 400));

        Assert.Equal(120, thumbnail.Width);
        Assert.Equal(80, thumbnail.Height);
    }

    [Fact]
    public async Task RenderAsync_KeepsContentInPlaceWithoutOrientation()
    {
        var source = TestImages.WriteJpeg(_directory.Path, 800, 400);

        using var thumbnail = TestImages.Decode(await RenderAsync(source, maxEdge: 200));

        Assert.True(TestImages.IsRed(thumbnail.GetPixel(20, 50)));
        Assert.True(TestImages.IsBlue(thumbnail.GetPixel(180, 50)));
    }

    [Fact]
    public async Task RenderAsync_RotatesClockwiseForExifOrientationSix()
    {
        // Stored landscape, red left; turned 90° clockwise the red half ends up on top.
        var source = TestImages.WriteJpeg(_directory.Path, 800, 400, exifOrientation: 6);

        using var thumbnail = TestImages.Decode(await RenderAsync(source, maxEdge: 200));

        Assert.Equal(100, thumbnail.Width);
        Assert.Equal(200, thumbnail.Height);
        Assert.True(TestImages.IsRed(thumbnail.GetPixel(50, 20)));
        Assert.True(TestImages.IsBlue(thumbnail.GetPixel(50, 180)));
    }

    [Fact]
    public async Task RenderAsync_RotatesCounterClockwiseForExifOrientationEight()
    {
        var source = TestImages.WriteJpeg(_directory.Path, 800, 400, exifOrientation: 8);

        using var thumbnail = TestImages.Decode(await RenderAsync(source, maxEdge: 200));

        Assert.Equal(100, thumbnail.Width);
        Assert.True(TestImages.IsBlue(thumbnail.GetPixel(50, 20)));
        Assert.True(TestImages.IsRed(thumbnail.GetPixel(50, 180)));
    }

    [Fact]
    public async Task RenderAsync_TurnsUpsideDownForExifOrientationThree()
    {
        var source = TestImages.WriteJpeg(_directory.Path, 800, 400, exifOrientation: 3);

        using var thumbnail = TestImages.Decode(await RenderAsync(source, maxEdge: 200));

        Assert.Equal(200, thumbnail.Width);
        Assert.True(TestImages.IsBlue(thumbnail.GetPixel(20, 50)));
        Assert.True(TestImages.IsRed(thumbnail.GetPixel(180, 50)));
    }

    [Fact]
    public async Task RenderAsync_ReturnsTheSizeOfTheUprightThumbnail()
    {
        var source = TestImages.WriteJpeg(_directory.Path, 1600, 1200, exifOrientation: 6);
        using var output = new MemoryStream();

        var size = await _renderer.RenderAsync(source, output, 400, TestContext.Current.CancellationToken);

        Assert.Equal(new PixelSize(300, 400), size);
    }

    [Fact]
    public async Task RenderAsync_HandlesCameraSizedImages()
    {
        var source = TestImages.WriteJpeg(_directory.Path, 4000, 3000);

        using var thumbnail = TestImages.Decode(await RenderAsync(source, maxEdge: 400));

        Assert.Equal(400, thumbnail.Width);
        Assert.Equal(300, thumbnail.Height);
    }

    [Fact]
    public async Task RenderAsync_ThrowsForFilesThatAreNoImage()
    {
        var source = Path.Combine(_directory.Path, "notes.jpg");
        await File.WriteAllTextAsync(source, "not an image", TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<InvalidDataException>(() => RenderAsync(source, maxEdge: 400));
    }

    [Fact]
    public async Task RenderAsync_ThrowsForMissingFiles()
    {
        var source = Path.Combine(_directory.Path, "missing.jpg");

        await Assert.ThrowsAsync<FileNotFoundException>(() => RenderAsync(source, maxEdge: 400));
    }

    [Fact]
    public async Task RenderAsync_RejectsNonPositiveMaximum()
    {
        var source = TestImages.WriteJpeg(_directory.Path, 100, 100);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => RenderAsync(source, maxEdge: 0));
    }

    private async Task<byte[]> RenderAsync(string source, int maxEdge)
    {
        using var output = new MemoryStream();
        await _renderer.RenderAsync(source, output, maxEdge, TestContext.Current.CancellationToken);

        return output.ToArray();
    }
}
