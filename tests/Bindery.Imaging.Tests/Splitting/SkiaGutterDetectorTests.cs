using Bindery.Core.Imaging;
using Bindery.Core.Splitting;
using Bindery.Imaging.Splitting;
using Bindery.Imaging.Tests.Infrastructure;
using SkiaSharp;

namespace Bindery.Imaging.Tests.Splitting;

public sealed class SkiaGutterDetectorTests : IDisposable
{
    /// <summary>Allowed distance from the true fold, as a fraction of the image width.</summary>
    private const double Tolerance = 0.02;

    /// <summary>Allowed distance from a visible crease, which places the line exactly.</summary>
    private const double CreaseTolerance = 0.006;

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

    [Fact]
    public async Task DetectAsync_PlacesTheLineOnAThinCreaseRatherThanTheMiddleOfTheGap()
    {
        // The gap reaches from 0.45 to 0.54, so its middle (0.495) is clearly away from the crease.
        var spec = new DoublePageSpec { GutterX = 0.47, ShadowDepth = 0, CreaseDepth = 12, InnerMargin = 0.02, RightInnerMargin = 0.07 };

        var detection = await DetectAsync(spec);

        AssertOnCrease(detection, 0.47);
        Assert.True(detection.Confidence >= 0.6, $"Confidence {detection.Confidence:F2} is too low for a clear crease.");
    }

    [Fact]
    public async Task DetectAsync_FindsACreaseBetweenPagesOfDifferentBrightness()
    {
        var spec = new DoublePageSpec
        {
            GutterX = 0.52,
            ShadowDepth = 0,
            CreaseDepth = 10,
            RightInnerMargin = 0.07,
            LeftPaper = new SKColor(245, 242, 232),
            RightPaper = new SKColor(215, 210, 200),
        };

        var detection = await DetectAsync(spec);

        AssertOnCrease(detection, 0.52);
    }

    [Theory]
    [InlineData(1.5)]
    [InlineData(-1.5)]
    public async Task DetectAsync_FindsATiltedFoldAtMidHeight(double tiltDegrees)
    {
        var spec = new DoublePageSpec { GutterX = 0.48, ShadowDepth = 0, CreaseDepth = 12, RightInnerMargin = 0.07, TiltDegrees = tiltDegrees };

        var detection = await DetectAsync(spec);

        AssertOnCrease(detection, 0.48);
    }

    [Fact]
    public async Task DetectAsync_FindsAFoldTiltedMoreThanTheSearchedTilt()
    {
        var spec = new DoublePageSpec { GutterX = 0.48, ShadowDepth = 0, CreaseDepth = 12, RightInnerMargin = 0.07, TiltDegrees = 4 };

        var detection = await DetectAsync(spec);

        Assert.InRange(detection.SplitX, 0.48 - Tolerance, 0.48 + Tolerance);
    }

    [Fact]
    public async Task DetectAsync_FindsTheFoldInSmallFaintPrint()
    {
        // Small, grey "print" with noise has far weaker edges than the default text (the fixed threshold of
        // the first detector switched the text cue off for real photos like this).
        var spec = new DoublePageSpec
        {
            GutterX = 0.49,
            ShadowDepth = 0,
            CreaseDepth = 8,
            RightInnerMargin = 0.07,
            TextScale = 0.35,
            Ink = new SKColor(120, 115, 110),
            Noise = 4,
        };

        var detection = await DetectAsync(spec);

        AssertOnCrease(detection, 0.49);
        Assert.True(detection.Confidence >= CaptureSplit.UncertainBelow, $"Confidence {detection.Confidence:F2} is too low.");
    }

    [Fact]
    public async Task DetectAsync_TakesTheMiddleOfTheGapWithoutCreaseOrShadow()
    {
        var spec = new DoublePageSpec { GutterX = 0.47, ShadowDepth = 0, InnerMargin = 0.03, RightInnerMargin = 0.05 };

        var detection = await DetectAsync(spec);

        Assert.InRange(detection.SplitX, 0.48 - Tolerance / 2, 0.48 + Tolerance / 2);
        Assert.True(detection.Confidence >= CaptureSplit.UncertainBelow, $"Confidence {detection.Confidence:F2} is too low for a clear gap.");
    }

    [Fact]
    public async Task DetectAsync_FindsTheCreaseNextToABlankPage()
    {
        var spec = new DoublePageSpec { GutterX = 0.52, ShadowDepth = 0, CreaseDepth = 15, LeftPageBlank = true };

        var detection = await DetectAsync(spec);

        AssertOnCrease(detection, 0.52);
    }

    [Fact]
    public async Task DetectAsync_FlagsABlankPageNextToTextWithoutAVisibleFold()
    {
        var spec = new DoublePageSpec { GutterX = 0.52, ShadowDepth = 0, LeftPageBlank = true };

        var detection = await DetectAsync(spec);

        Assert.True(detection.Confidence < CaptureSplit.UncertainBelow, $"Confidence {detection.Confidence:F2} claims a fold that is not visible.");
    }

    [Fact]
    public async Task DetectAsync_IgnoresADrawingAcrossTheFold()
    {
        var spec = new DoublePageSpec { GutterX = 0.53, HasText = false, HasDrawing = true, ShadowDepth = 0, CreaseDepth = 14 };

        var detection = await DetectAsync(spec);

        AssertOnCrease(detection, 0.53);
    }

    [Fact]
    public async Task DetectAsync_IgnoresAFingerOverTheFold()
    {
        var spec = new DoublePageSpec { GutterX = 0.49, ShadowDepth = 0, CreaseDepth = 12, RightInnerMargin = 0.07, HasFinger = true };

        var detection = await DetectAsync(spec);

        AssertOnCrease(detection, 0.49);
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

    private static void AssertOnCrease(GutterDetection detection, double creaseX)
    {
        Assert.InRange(detection.SplitX, creaseX - CreaseTolerance, creaseX + CreaseTolerance);
    }

    private async Task<GutterDetection> DetectAsync(DoublePageSpec spec)
    {
        var path = DoublePageImages.WriteJpeg(_directory.Path, spec);

        return await _detector.DetectAsync(path, TestContext.Current.CancellationToken);
    }
}
