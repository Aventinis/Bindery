using Bindery.Imaging.Thumbnails;
using SkiaSharp;

namespace Bindery.Imaging.Tests.Thumbnails;

public sealed class OrientationTransformTests
{
    private const int Width = 40;
    private const int Height = 30;

    public static TheoryData<SKEncodedOrigin, int, int> UprightSizes => new()
    {
        { SKEncodedOrigin.TopLeft, Width, Height },
        { SKEncodedOrigin.TopRight, Width, Height },
        { SKEncodedOrigin.BottomRight, Width, Height },
        { SKEncodedOrigin.BottomLeft, Width, Height },
        { SKEncodedOrigin.LeftTop, Height, Width },
        { SKEncodedOrigin.RightTop, Height, Width },
        { SKEncodedOrigin.RightBottom, Height, Width },
        { SKEncodedOrigin.LeftBottom, Height, Width },
    };

    [Theory]
    [MemberData(nameof(UprightSizes))]
    public void For_SwapsSidesOnlyForQuarterTurns(SKEncodedOrigin origin, int expectedWidth, int expectedHeight)
    {
        var transform = OrientationTransform.For(origin, Width, Height);

        Assert.Equal(expectedWidth, transform.Width);
        Assert.Equal(expectedHeight, transform.Height);
    }

    [Theory]
    [MemberData(nameof(UprightSizes))]
    public void For_MapsAllStoredCornersOntoUprightCorners(SKEncodedOrigin origin, int expectedWidth, int expectedHeight)
    {
        var transform = OrientationTransform.For(origin, Width, Height);
        SKPoint[] storedCorners = [new(0, 0), new(Width, 0), new(0, Height), new(Width, Height)];
        SKPoint[] uprightCorners = [new(0, 0), new(expectedWidth, 0), new(0, expectedHeight), new(expectedWidth, expectedHeight)];

        var mapped = storedCorners.Select(transform.Matrix.MapPoint).ToArray();

        Assert.All(uprightCorners, corner => Assert.Contains(corner, mapped));
    }

    [Fact]
    public void For_RightTopMovesStoredTopLeftToUprightTopRight()
    {
        var transform = OrientationTransform.For(SKEncodedOrigin.RightTop, Width, Height);

        Assert.Equal(new SKPoint(Height, 0), transform.Matrix.MapPoint(0, 0));
    }

    [Fact]
    public void For_LeftBottomMovesStoredTopLeftToUprightBottomLeft()
    {
        var transform = OrientationTransform.For(SKEncodedOrigin.LeftBottom, Width, Height);

        Assert.Equal(new SKPoint(0, Width), transform.Matrix.MapPoint(0, 0));
    }
}
