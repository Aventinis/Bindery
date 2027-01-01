using Bindery.Imaging.Preparation;
using SkiaSharp;

namespace Bindery.Imaging.Tests.Preparation;

public sealed class PageAreaTests
{
    private const float Tolerance = 0.01f;

    [Theory]
    [InlineData(0)]
    [InlineData(7.5)]
    [InlineData(-18)]
    public void FromArea_UndoesToArea(double degrees)
    {
        var area = new PageArea(new SKPoint(300, 420), new SKSize(400, 600), degrees);
        var point = new SKPoint(123, 456);

        var back = area.FromArea(area.ToArea(point));

        AssertNear(point, back);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7.5)]
    [InlineData(-18)]
    public void ToAreaMatrix_MapsLikeToArea(double degrees)
    {
        var area = new PageArea(new SKPoint(300, 420), new SKSize(400, 600), degrees);
        var point = new SKPoint(123, 456);

        AssertNear(area.ToArea(point), area.ToAreaMatrix().MapPoint(point));
    }

    [Fact]
    public void ToArea_MapsTheCentreToTheMiddleOfTheArea()
    {
        var area = new PageArea(new SKPoint(300, 420), new SKSize(400, 600), 12);

        AssertNear(new SKPoint(200, 300), area.ToArea(area.Centre));
    }

    [Fact]
    public void ToArea_LevelsALineThatRisesToTheRight()
    {
        var area = new PageArea(new SKPoint(500, 500), new SKSize(400, 400), 10);
        var radians = 10 * Math.PI / 180;
        var start = new SKPoint(400, 500);
        var end = new SKPoint((float)(400 + (200 * Math.Cos(radians))), (float)(500 - (200 * Math.Sin(radians))));

        Assert.Equal(area.ToArea(start).Y, area.ToArea(end).Y, Tolerance);
    }

    [Fact]
    public void Bounds_HoldsTheTurnedCorners()
    {
        var area = new PageArea(new SKPoint(500, 500), new SKSize(200, 100), 90);

        var bounds = area.Bounds();

        Assert.Equal(450, bounds.Left, Tolerance);
        Assert.Equal(400, bounds.Top, Tolerance);
        Assert.Equal(550, bounds.Right, Tolerance);
        Assert.Equal(600, bounds.Bottom, Tolerance);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-6)]
    [InlineData(15)]
    public void ToOutput_MapsTheAreaOntoTheOutput(double degrees)
    {
        var area = new PageArea(new SKPoint(300, 420), new SKSize(400, 600), degrees);
        var output = new SKSizeI(800, 1200);
        var matrix = area.ToOutput(output);

        AssertNear(new SKPoint(0, 0), matrix.MapPoint(area.FromArea(new SKPoint(0, 0))));
        AssertNear(new SKPoint(800, 1200), matrix.MapPoint(area.FromArea(new SKPoint(400, 600))));
        AssertNear(new SKPoint(800, 0), matrix.MapPoint(area.FromArea(new SKPoint(400, 0))));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(9)]
    [InlineData(-14)]
    public void TurnedFrame_TurnsLikeTheAreaItCreates(double degrees)
    {
        var frame = new TurnedFrame(600, 800, degrees);
        var turned = new SKRect(100, 150, 450, 700);

        var area = frame.Area(turned);

        Assert.Equal(degrees, area.Degrees);
        Assert.Equal(new SKSize(350, 550), area.Size);
        AssertNear(new SKPoint(0, 0), area.ToArea(frame.TurnBack(new SKPoint(100, 150))));
        AssertNear(new SKPoint(350, 550), area.ToArea(frame.TurnBack(new SKPoint(450, 700))));
    }

    [Fact]
    public void TurnedFrame_BoundsOfTheImageHoldItsCorners()
    {
        var frame = new TurnedFrame(600, 800, 20);
        var image = new SKRect(0, 0, 600, 800);

        var bounds = frame.Bounds(image);

        foreach (var corner in new[] { new SKPoint(0, 0), new SKPoint(600, 0), new SKPoint(600, 800), new SKPoint(0, 800) })
        {
            var turned = frame.Turn(corner);

            Assert.InRange(turned.X, bounds.Left - Tolerance, bounds.Right + Tolerance);
            Assert.InRange(turned.Y, bounds.Top - Tolerance, bounds.Bottom + Tolerance);
        }

        AssertNear(new SKPoint(123, 456), frame.TurnBack(frame.Turn(new SKPoint(123, 456))));
    }

    private static void AssertNear(SKPoint expected, SKPoint actual)
    {
        Assert.Equal(expected.X, actual.X, 0.05f);
        Assert.Equal(expected.Y, actual.Y, 0.05f);
    }
}
