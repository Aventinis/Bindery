using Bindery.Imaging.Decoding;
using Bindery.Imaging.Tests.Infrastructure;
using SkiaSharp;

namespace Bindery.Imaging.Tests.Decoding;

public sealed class ReducedDecodeTests : IDisposable
{
    private readonly TemporaryDirectory _directory = new();

    public void Dispose()
    {
        _directory.Dispose();
    }

    [Theory]
    [InlineData(3264, 2448, 1600, 0.5f)]
    [InlineData(4000, 3000, 1600, 0.5f)]
    [InlineData(2448, 3264, 1224, 0.375f)]
    [InlineData(8000, 6000, 1600, 0.25f)]
    [InlineData(1600, 1100, 1600, 1f)]
    [InlineData(800, 600, 1600, 1f)]
    [InlineData(40000, 100, 1600, 0.125f)]
    public void GetReduction_KeepsTheLongerEdgeAtLeastTheMinimum(int width, int height, int minEdge, float expected)
    {
        var reduction = ImageDecoder.GetReduction(new SKSizeI(width, height), minEdge);

        Assert.Equal(expected, reduction);
    }

    [Fact]
    public void DecodesAJpegAtTheReducedSizeWithoutResampling()
    {
        var path = TestImages.WriteJpeg(_directory.Path, 3264, 2448);

        using var bitmap = ImageDecoder.DecodeUprightReduced(path, 1600, TestContext.Current.CancellationToken);

        Assert.Equal(1632, bitmap.Width);
        Assert.Equal(1224, bitmap.Height);
    }

    [Fact]
    public void TurnsTheReducedImageUpright()
    {
        var path = TestImages.WriteJpeg(_directory.Path, 3264, 2448, exifOrientation: 6);

        using var bitmap = ImageDecoder.DecodeUprightReduced(path, 1600, TestContext.Current.CancellationToken);

        Assert.Equal(1224, bitmap.Width);
        Assert.Equal(1632, bitmap.Height);
    }

    [Fact]
    public void KeepsAnImageThatIsNotLargerThanTheMinimum()
    {
        var path = TestImages.WriteJpeg(_directory.Path, 1200, 900);

        using var bitmap = ImageDecoder.DecodeUprightReduced(path, 1600, TestContext.Current.CancellationToken);

        Assert.Equal(1200, bitmap.Width);
        Assert.Equal(900, bitmap.Height);
    }

    [Fact]
    public void ScalesAnImageThatCannotBeReducedEnough()
    {
        var path = WritePng(4000, 1000);

        using var bitmap = ImageDecoder.DecodeUprightReduced(path, 1600, TestContext.Current.CancellationToken);

        Assert.Equal(1600, bitmap.Width);
        Assert.Equal(400, bitmap.Height);
    }

    private string WritePng(int width, int height)
    {
        var path = Path.Combine(_directory.Path, $"{Guid.NewGuid():N}.png");

        using var bitmap = new SKBitmap(width, height);
        using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        using var file = File.Create(path);
        data.SaveTo(file);

        return path;
    }
}
