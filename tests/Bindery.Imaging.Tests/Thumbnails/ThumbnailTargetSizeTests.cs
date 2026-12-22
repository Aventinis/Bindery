using Bindery.Imaging.Thumbnails;
using SkiaSharp;

namespace Bindery.Imaging.Tests.Thumbnails;

public sealed class ThumbnailTargetSizeTests
{
    [Theory]
    [InlineData(4000, 3000, 400, 400, 300)]
    [InlineData(3000, 4000, 400, 300, 400)]
    [InlineData(400, 300, 400, 400, 300)]
    [InlineData(100, 50, 400, 100, 50)]
    [InlineData(10000, 10, 400, 400, 1)]
    public void GetTargetSize_FitsLongerEdgeWithoutEnlarging(int width, int height, int maxEdge, int expectedWidth, int expectedHeight)
    {
        var size = SkiaThumbnailRenderer.GetTargetSize(new SKSizeI(width, height), maxEdge);

        Assert.Equal(new SKSizeI(expectedWidth, expectedHeight), size);
    }
}
