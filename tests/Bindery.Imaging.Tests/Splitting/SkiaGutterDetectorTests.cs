using Bindery.Core.Imaging;
using Bindery.Imaging.Splitting;
using Bindery.Imaging.Tests.Infrastructure;
using SkiaSharp;

namespace Bindery.Imaging.Tests.Splitting;

public sealed class SkiaGutterDetectorTests : IDisposable
{
    /// <summary>Allowed distance from the true fold, as a fraction of the image width.</summary>
    private const double Tolerance = 0.02;

    private readonly TemporaryDirectory _directory = new();
    private readonly SkiaGutterDetector _detector = new();

    public void Dispose()
    {
        _directory.Dispose();
    }

    [Theory]
    [InlineData(0.5)]
    [InlineData(0.42)]
    [InlineData(0.6)]
    public async Task DetectAsync_FindsAShadowedFold(double gutterX)
    {
        var detection = await DetectAsync(new DoublePageSpec { GutterX = gutterX });

        Assert.InRange(detection.SplitX, gutterX - Tolerance, gutterX + Tolerance);
        Assert.True(detection.Confidence >= 0.3, $"Confidence {detection.Confidence:F2} is too low for a clear fold.");
    }

    [Fact]
    public async Task DetectAsync_FindsTheGapBetweenPagesWithoutShadow()
    {
        var detection = await DetectAsync(new DoublePageSpec { GutterX = 0.46, ShadowDepth = 0 });

        Assert.InRange(detection.SplitX, 0.46 - Tolerance, 0.46 + Tolerance);
    }

    [Fact]
    public async Task DetectAsync_FindsAShadowOnBlankPages()
    {
        var detection = await DetectAsync(new DoublePageSpec { GutterX = 0.55, HasText = false });

        Assert.InRange(detection.SplitX, 0.55 - Tolerance, 0.55 + Tolerance);
    }

    [Fact]
    public async Task DetectAsync_HandlesPagesOfDifferentBrightness()
    {
        var spec = new DoublePageSpec
        {
            GutterX = 0.53,
            LeftPaper = new SKColor(250, 248, 240),
            RightPaper = new SKColor(190, 185, 175),
        };

        var detection = await DetectAsync(spec);

        Assert.InRange(detection.SplitX, 0.53 - Tolerance, 0.53 + Tolerance);
    }

    [Fact]
    public async Task DetectAsync_HandlesNoise()
    {
        var detection = await DetectAsync(new DoublePageSpec { GutterX = 0.48, Noise = 25, ShadowDepth = 40 });

        Assert.InRange(detection.SplitX, 0.48 - Tolerance, 0.48 + Tolerance);
    }

    [Fact]
    public async Task DetectAsync_IgnoresTheEdgeOfABookThatDoesNotFillThePhoto()
    {
        var spec = new DoublePageSpec
        {
            GutterX = 0.5,
            ShadowDepth = 30,
            Book = new SKRect(0.27f, 0.2f, 0.73f, 0.8f),
            InnerMargin = 0.02,
        };

        var detection = await DetectAsync(spec);

        Assert.InRange(detection.SplitX, 0.5 - Tolerance, 0.5 + Tolerance);
    }

    [Theory]
    [InlineData((ushort)6)]
    [InlineData((ushort)8)]
    public async Task DetectAsync_ReportsThePositionInTheUprightImage(ushort exifOrientation)
    {
        var path = DoublePageImages.WriteJpeg(_directory.Path, new DoublePageSpec { GutterX = 0.4 }, exifOrientation);

        var detection = await _detector.DetectAsync(path, TestContext.Current.CancellationToken);

        Assert.InRange(detection.SplitX, 0.4 - Tolerance, 0.4 + Tolerance);
    }

    [Fact]
    public async Task DetectAsync_HandlesCameraSizedPhotos()
    {
        var detection = await DetectAsync(new DoublePageSpec { Width = 4000, Height = 3000, GutterX = 0.52 });

        Assert.InRange(detection.SplitX, 0.52 - Tolerance, 0.52 + Tolerance);
    }

    [Fact]
    public async Task DetectAsync_ReturnsTheCentreWithoutConfidenceForAUniformImage()
    {
        using var bitmap = new SKBitmap(800, 600);
        bitmap.Erase(new SKColor(200, 200, 200));
        var path = TestImages.WriteJpeg(_directory.Path, bitmap);

        var detection = await _detector.DetectAsync(path, TestContext.Current.CancellationToken);

        Assert.Equal(new GutterDetection(0.5, 0), detection);
    }

    [Fact]
    public async Task DetectAsync_ReturnsTheCentreForTinyImages()
    {
        var path = TestImages.WriteJpeg(_directory.Path, 4, 4);

        var detection = await _detector.DetectAsync(path, TestContext.Current.CancellationToken);

        Assert.Equal(new GutterDetection(0.5, 0), detection);
    }

    [Fact]
    public async Task DetectAsync_ThrowsForFilesThatAreNoImage()
    {
        var path = Path.Combine(_directory.Path, "not-an-image.jpg");
        await File.WriteAllTextAsync(path, "plain text", TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<InvalidDataException>(() => _detector.DetectAsync(path, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task DetectAsync_ThrowsForMissingFiles()
    {
        var path = Path.Combine(_directory.Path, "missing.jpg");

        await Assert.ThrowsAsync<FileNotFoundException>(() => _detector.DetectAsync(path, TestContext.Current.CancellationToken));
    }

    private async Task<GutterDetection> DetectAsync(DoublePageSpec spec)
    {
        var path = DoublePageImages.WriteJpeg(_directory.Path, spec);

        return await _detector.DetectAsync(path, TestContext.Current.CancellationToken);
    }
}
