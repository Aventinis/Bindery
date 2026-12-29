using Bindery.Core.Models;
using Bindery.Imaging.Preparation;
using Bindery.Imaging.Tests.Infrastructure;
using SkiaSharp;

namespace Bindery.Imaging.Tests.Preparation;

public sealed class PageRegionDecoderTests : IDisposable
{
    private static readonly SKColor _leftPaper = new(240, 150, 150);
    private static readonly SKColor _rightPaper = new(150, 150, 240);

    private readonly TemporaryDirectory _directory = new();

    public void Dispose()
    {
        _directory.Dispose();
    }

    [Theory]
    [InlineData(null)]
    [InlineData((ushort)6)]
    [InlineData((ushort)8)]
    public void Decode_CutsTheLeftPageOfTheUprightPhoto(ushort? exifOrientation)
    {
        var path = WriteDoublePage(exifOrientation);

        using var page = PageRegionDecoder.Decode(path, PageSide.Left, 0.4, 4000, TestContext.Current.CancellationToken);

        Assert.Equal(640, page.Width);
        Assert.Equal(1100, page.Height);
        Assert.True(IsReddish(page.GetPixel(page.Width / 2, page.Height / 2)), "The left page is not the reddish one.");
    }

    [Theory]
    [InlineData(null)]
    [InlineData((ushort)6)]
    [InlineData((ushort)8)]
    public void Decode_CutsTheRightPageOfTheUprightPhoto(ushort? exifOrientation)
    {
        var path = WriteDoublePage(exifOrientation);

        using var page = PageRegionDecoder.Decode(path, PageSide.Right, 0.4, 4000, TestContext.Current.CancellationToken);

        Assert.Equal(960, page.Width);
        Assert.Equal(1100, page.Height);
        Assert.True(IsBluish(page.GetPixel(page.Width / 2, page.Height / 2)), "The right page is not the bluish one.");
    }

    [Theory]
    [InlineData(550, 480, 550)]
    [InlineData(400, 349, 400)]
    public void Decode_ScalesThePageNotThePhoto(int maxLongEdge, int width, int height)
    {
        var path = WriteDoublePage(exifOrientation: null);

        using var page = PageRegionDecoder.Decode(path, PageSide.Right, 0.4, maxLongEdge, TestContext.Current.CancellationToken);

        Assert.Equal(width, page.Width);
        Assert.Equal(height, page.Height);
        Assert.True(IsBluish(page.GetPixel(page.Width / 2, page.Height / 2)), "The right page is not the bluish one.");
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(1.0)]
    [InlineData(-0.2)]
    public void Decode_RejectsASplitOutsideThePhoto(double splitX)
    {
        var path = WriteDoublePage(exifOrientation: null);

        Assert.Throws<ArgumentException>(() => PageRegionDecoder.Decode(path, PageSide.Left, splitX, 2048, TestContext.Current.CancellationToken));
    }

    [Fact]
    public void Decode_IgnoresTheSplitForASinglePage()
    {
        var path = WriteDoublePage(exifOrientation: 6);

        using var page = PageRegionDecoder.Decode(path, PageSide.Single, 0.4, 4000, TestContext.Current.CancellationToken);

        Assert.Equal(1600, page.Width);
        Assert.Equal(1100, page.Height);
    }

    [Theory]
    [InlineData(null)]
    [InlineData((ushort)6)]
    [InlineData((ushort)8)]
    public void MeasurePage_ReturnsTheUprightPageAtFullSize(ushort? exifOrientation)
    {
        var path = WriteDoublePage(exifOrientation);

        var size = PageRegionDecoder.MeasurePage(path, PageSide.Right, 0.4);

        Assert.Equal(new SKSize(960, 1100), size);
    }

    [Theory]
    [InlineData(null)]
    [InlineData((ushort)6)]
    [InlineData((ushort)8)]
    public void DecodePart_CutsThePartOfTheUprightPage(ushort? exifOrientation)
    {
        var path = WriteDoublePage(exifOrientation);
        var part = new SKRect(0.25f, 0.5f, 0.75f, 1);

        using var decoded = PageRegionDecoder.DecodePart(path, PageSide.Right, 0.4, part, 1, TestContext.Current.CancellationToken);

        AssertCovers(decoded.Covered, part);
        Assert.Equal(decoded.Covered.Width * 960, decoded.Bitmap.Width, 1.0);
        Assert.Equal(decoded.Covered.Height * 1100, decoded.Bitmap.Height, 1.0);
        Assert.True(IsBluish(decoded.Bitmap.GetPixel(decoded.Bitmap.Width / 2, decoded.Bitmap.Height / 2)), "The part is not on the right page.");
    }

    [Fact]
    public void DecodePart_DecodesAtTheRequestedScale()
    {
        var path = WriteDoublePage(exifOrientation: 6);
        var part = new SKRect(0, 0, 1, 1);

        using var decoded = PageRegionDecoder.DecodePart(path, PageSide.Left, 0.4, part, 0.5, TestContext.Current.CancellationToken);

        AssertCovers(decoded.Covered, part);
        Assert.InRange(decoded.Bitmap.Width, 320, 639);
        Assert.InRange(decoded.Bitmap.Height, 550, 1099);
        Assert.True(IsReddish(decoded.Bitmap.GetPixel(decoded.Bitmap.Width / 2, decoded.Bitmap.Height / 2)), "The part is not on the left page.");
    }

    [Fact]
    public void DecodePart_ClipsAPartThatReachesPastThePage()
    {
        var path = WriteDoublePage(exifOrientation: null);

        using var decoded = PageRegionDecoder.DecodePart(path, PageSide.Right, 0.4, new SKRect(-0.2f, 0.9f, 0.5f, 1.3f), 1, TestContext.Current.CancellationToken);

        AssertCovers(decoded.Covered, new SKRect(0, 0.9f, 0.5f, 1));
    }

    [Fact]
    public void DecodePart_RejectsAPartOutsideThePage()
    {
        var path = WriteDoublePage(exifOrientation: null);

        Assert.Throws<InvalidDataException>(() => PageRegionDecoder.DecodePart(path, PageSide.Right, 0.4, new SKRect(1.1f, 0, 1.5f, 1), 1, TestContext.Current.CancellationToken));
    }

    [Fact]
    public void GetDecodeSize_UsesTheJpegReductionThatStillCoversThePage()
    {
        var path = TestImages.WriteJpeg(_directory.Path, 4000, 3000);
        using var codec = SKCodec.Create(path);

        var quarter = PageRegionDecoder.GetDecodeSize(codec, 0.25);
        var between = PageRegionDecoder.GetDecodeSize(codec, 0.3);

        Assert.Equal(new SKSizeI(1000, 750), quarter);
        Assert.InRange(between.Width, 1200, 3999);
        Assert.InRange(between.Height, 900, 2999);
    }

    [Fact]
    public void GetDecodeSize_DecodesAtFullSizeWhenNoReductionFits()
    {
        var path = TestImages.WriteJpeg(_directory.Path, 4000, 3000);
        using var codec = SKCodec.Create(path);

        Assert.Equal(new SKSizeI(4000, 3000), PageRegionDecoder.GetDecodeSize(codec, 1.0));
    }

    private static bool IsReddish(SKColor color)
    {
        return color.Red - color.Blue > 50;
    }

    private static bool IsBluish(SKColor color)
    {
        return color.Blue - color.Red > 50;
    }

    /// <summary>The decoded part holds the requested one; rounding outwards adds at most a pixel or two.</summary>
    private static void AssertCovers(SKRect covered, SKRect part)
    {
        const float Pixel = 0.003f;

        Assert.InRange(covered.Left, part.Left - Pixel, part.Left);
        Assert.InRange(covered.Top, part.Top - Pixel, part.Top);
        Assert.InRange(covered.Right, part.Right, part.Right + Pixel);
        Assert.InRange(covered.Bottom, part.Bottom, part.Bottom + Pixel);
    }

    private string WriteDoublePage(ushort? exifOrientation)
    {
        var spec = new DoublePageSpec
        {
            GutterX = 0.4,
            HasText = false,
            ShadowDepth = 0,
            LeftPaper = _leftPaper,
            RightPaper = _rightPaper,
        };

        return DoublePageImages.WriteJpeg(_directory.Path, spec, exifOrientation);
    }
}
