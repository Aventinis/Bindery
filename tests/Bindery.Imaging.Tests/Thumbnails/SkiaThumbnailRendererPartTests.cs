using Bindery.Core.Imaging;
using Bindery.Imaging.Tests.Infrastructure;
using Bindery.Imaging.Thumbnails;

namespace Bindery.Imaging.Tests.Thumbnails;

public sealed class SkiaThumbnailRendererPartTests : IDisposable
{
    private readonly TemporaryDirectory _directory = new();
    private readonly SkiaThumbnailRenderer _renderer = new();

    public void Dispose()
    {
        _directory.Dispose();
    }

    [Fact]
    public async Task RenderPartAsync_CutsTheLeftHalf()
    {
        var source = TestImages.WriteJpeg(_directory.Path, 800, 600);

        using var part = TestImages.Decode(await RenderPartAsync(source, new HorizontalRange(0, 0.5), maxEdge: 300));

        Assert.Equal(300, part.Height);
        Assert.Equal(200, part.Width);
        Assert.True(TestImages.IsRed(part.GetPixel(20, 150)));
        Assert.True(TestImages.IsRed(part.GetPixel(180, 150)));
    }

    [Fact]
    public async Task RenderPartAsync_CutsTheRightHalf()
    {
        var source = TestImages.WriteJpeg(_directory.Path, 800, 600);

        using var part = TestImages.Decode(await RenderPartAsync(source, new HorizontalRange(0.5, 1), maxEdge: 300));

        Assert.Equal(200, part.Width);
        Assert.True(TestImages.IsBlue(part.GetPixel(20, 150)));
        Assert.True(TestImages.IsBlue(part.GetPixel(180, 150)));
    }

    [Fact]
    public async Task RenderPartAsync_KeepsATallStripAtFullHeight()
    {
        // The image is limited to 300 px wide, but its left half alone may be 300 px tall.
        var source = TestImages.WriteJpeg(_directory.Path, 1600, 1200);

        using var part = TestImages.Decode(await RenderPartAsync(source, new HorizontalRange(0, 0.5), maxEdge: 300));

        Assert.Equal(300, part.Height);
        Assert.Equal(200, part.Width);
    }

    [Fact]
    public async Task RenderPartAsync_CutsTheUprightImage()
    {
        // Stored landscape with red left; turned clockwise red is on top, so both halves show red above blue.
        var source = TestImages.WriteJpeg(_directory.Path, 800, 400, exifOrientation: 6);

        using var part = TestImages.Decode(await RenderPartAsync(source, new HorizontalRange(0.5, 1), maxEdge: 400));

        Assert.Equal(400, part.Height);
        Assert.Equal(100, part.Width);
        Assert.True(TestImages.IsRed(part.GetPixel(50, 40)));
        Assert.True(TestImages.IsBlue(part.GetPixel(50, 360)));
    }

    [Fact]
    public async Task RenderPartAsync_WholeRangeMatchesRender()
    {
        var source = TestImages.WriteJpeg(_directory.Path, 1600, 1200);

        using var part = TestImages.Decode(await RenderPartAsync(source, HorizontalRange.Whole, maxEdge: 400));

        Assert.Equal(400, part.Width);
        Assert.Equal(300, part.Height);
    }

    [Fact]
    public async Task RenderPartAsync_RejectsUnreadableFiles()
    {
        var source = Path.Combine(_directory.Path, "broken.jpg");
        await File.WriteAllTextAsync(source, "not an image", TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<InvalidDataException>(() => RenderPartAsync(source, HorizontalRange.Whole, maxEdge: 100));
    }

    [Theory]
    [InlineData(-0.1, 0.5)]
    [InlineData(0.2, 1.1)]
    [InlineData(0.5, 0.5)]
    [InlineData(0.6, 0.4)]
    public void HorizontalRange_RejectsInvalidEdges(double left, double right)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new HorizontalRange(left, right));
    }

    private async Task<byte[]> RenderPartAsync(string source, HorizontalRange range, int maxEdge)
    {
        using var output = new MemoryStream();
        await _renderer.RenderPartAsync(source, range, output, maxEdge, TestContext.Current.CancellationToken);

        return output.ToArray();
    }
}
