using Bindery.Core.Scanning;
using Bindery.Imaging.Analysis;
using Bindery.Imaging.Sharpness;
using Bindery.Imaging.Tests.Infrastructure;
using SkiaSharp;

namespace Bindery.Imaging.Tests.Sharpness;

public sealed class EdgeWidthsTests
{
    [Fact]
    public void Measure_SharpTextHasNarrowEdges()
    {
        using var photo = DoublePageImages.Draw(new DoublePageSpec());

        var width = MeasureWhole(photo);

        Assert.NotNull(width);
        Assert.InRange(width.Value, 1.5, 2.5);
    }

    [Theory]
    [InlineData(0.5)]
    [InlineData(2)]
    public void Measure_SmallOrLargeSharpTextStaysNarrow(double textScale)
    {
        using var photo = DoublePageImages.Draw(new DoublePageSpec { TextScale = textScale });

        Assert.InRange(MeasureWhole(photo)!.Value, 1.5, CaptureSharpness.MaxEdgeWidth);
    }

    [Fact]
    public void Measure_NoisyPaperDoesNotHideSharpText()
    {
        using var photo = DoublePageImages.Draw(new DoublePageSpec { Noise = 12 });

        Assert.InRange(MeasureWhole(photo)!.Value, 1.5, CaptureSharpness.MaxEdgeWidth);
    }

    [Fact]
    public void Measure_BlurredTextHasWideEdges()
    {
        using var sharp = DoublePageImages.Draw(new DoublePageSpec());
        using var blurred = BlurredImages.Blur(sharp, 3, 3);

        Assert.True(MeasureWhole(blurred) > CaptureSharpness.MaxEdgeWidth);
    }

    [Theory]
    [InlineData(3, 0)]
    [InlineData(0, 3)]
    public void Measure_ShakeInOneDirectionCountsAsBlurred(float sigmaX, float sigmaY)
    {
        using var sharp = DoublePageImages.Draw(new DoublePageSpec());
        using var shaken = BlurredImages.Blur(sharp, sigmaX, sigmaY);

        Assert.True(MeasureWhole(shaken) > CaptureSharpness.MaxEdgeWidth);
    }

    [Fact]
    public void Measure_SlightBlurStaysBelowTheLimit()
    {
        using var sharp = DoublePageImages.Draw(new DoublePageSpec());
        using var blurred = BlurredImages.Blur(sharp, 0.8f, 0.8f);

        Assert.InRange(MeasureWhole(blurred)!.Value, 1.5, CaptureSharpness.MaxEdgeWidth);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(12)]
    public void Measure_BlankPaperCannotBeMeasured(int noise)
    {
        using var photo = DoublePageImages.Draw(new DoublePageSpec { HasText = false, ShadowDepth = 0, Noise = noise });
        var luminance = LuminanceImage.FromBitmap(photo);

        // The paper of the right page only, without the background around the book.
        var left = (int)(0.55 * photo.Width);
        var right = (int)(0.9 * photo.Width);
        var cropped = Crop(luminance, left, right, (int)(0.1 * photo.Height), (int)(0.9 * photo.Height));

        Assert.Null(EdgeWidths.Measure(cropped, 0, cropped.Width));
    }

    [Fact]
    public void Measure_MeasuresEachStripOnItsOwn()
    {
        using var sharp = DoublePageImages.Draw(new DoublePageSpec());
        using var rightBlurred = BlurredImages.Blur(sharp, 3, 3, left: 0.5);
        var luminance = LuminanceImage.FromBitmap(rightBlurred);
        var middle = luminance.Width / 2;

        Assert.True(EdgeWidths.Measure(luminance, 0, middle) <= CaptureSharpness.MaxEdgeWidth);
        Assert.True(EdgeWidths.Measure(luminance, middle, luminance.Width) > CaptureSharpness.MaxEdgeWidth);
    }

    [Fact]
    public void Measure_StripNarrowerThanItsBorderCannotBeMeasured()
    {
        using var photo = DoublePageImages.Draw(new DoublePageSpec());
        var luminance = LuminanceImage.FromBitmap(photo);

        Assert.Null(EdgeWidths.Measure(luminance, 100, 120));
    }

    private static double? MeasureWhole(SKBitmap photo)
    {
        var luminance = LuminanceImage.FromBitmap(photo);

        return EdgeWidths.Measure(luminance, 0, luminance.Width);
    }

    private static LuminanceImage Crop(LuminanceImage image, int left, int right, int top, int bottom)
    {
        var width = right - left;
        var height = bottom - top;
        var values = new float[width * height];

        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                values[(y * width) + x] = image[left + x, top + y];
            }
        }

        return new LuminanceImage(width, height, values);
    }
}
