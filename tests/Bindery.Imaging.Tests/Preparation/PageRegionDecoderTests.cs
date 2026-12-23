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
