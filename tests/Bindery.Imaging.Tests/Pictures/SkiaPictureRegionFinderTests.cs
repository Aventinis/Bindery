using Bindery.Core.Imaging;
using Bindery.Imaging.Pictures;
using Bindery.Imaging.Tests.Infrastructure;
using SkiaSharp;

namespace Bindery.Imaging.Tests.Pictures;

/// <summary>Synthetic pages (<see cref="PicturePageBuilder"/>) with pictures at different places and lookalikes.</summary>
public sealed class SkiaPictureRegionFinderTests
{
    /// <summary>A region may miss the picture's edges by about a cell of half a line.</summary>
    private const double Tolerance = 0.03;

    private const int Width = PicturePageBuilder.Width;
    private const int Height = PicturePageBuilder.Height;

    [Fact]
    public void Find_FindsAPictureBetweenTwoParagraphs()
    {
        var picture = new SKRect(150, 480, 650, 780);
        var page = new PicturePageBuilder().Text(100, 450).Picture(picture).Text(820, 1150);

        AssertFinds(page, picture);
    }

    [Fact]
    public void Find_FindsAPictureAtTheTopOfThePage()
    {
        var picture = new SKRect(150, 70, 650, 420);
        var page = new PicturePageBuilder().Picture(picture).Text(460, 1150);

        AssertFinds(page, picture);
    }

    [Fact]
    public void Find_FindsAPictureAtTheBottomOfThePage()
    {
        var picture = new SKRect(150, 760, 650, 1140);
        var page = new PicturePageBuilder().Text(60, 720).Picture(picture);

        AssertFinds(page, picture);
    }

    [Fact]
    public void Find_FindsAMapWithLabelsAsOnePicture()
    {
        var map = new SKRect(120, 420, 680, 860);
        var page = new PicturePageBuilder()
            .Text(60, 390)
            .Picture(map)
            .Label(260, 520, 90)
            .Label(430, 700, 70)
            .Text(900, 1150);

        AssertFinds(page, map);
    }

    [Fact]
    public void Find_FindsNothingOnAPageOfText()
    {
        var (image, layout) = new PicturePageBuilder().Text(60, 1150).Build();

        Assert.Empty(SkiaPictureRegionFinder.Find(image, layout));
    }

    [Fact]
    public void Find_FindsNothingInTheBlankSpaceAtAChaptersEnd()
    {
        var (image, layout) = new PicturePageBuilder().Text(60, 420).Build();

        Assert.Empty(SkiaPictureRegionFinder.Find(image, layout));
    }

    [Fact]
    public void Find_TakesASmallOrnamentForNoPicture()
    {
        var (image, layout) = new PicturePageBuilder().Text(60, 420).Picture(new SKRect(330, 470, 470, 530)).Build();

        Assert.Empty(SkiaPictureRegionFinder.Find(image, layout));
    }

    [Fact]
    public void Find_TakesAShadowAtThePagesEdgeForNoPicture()
    {
        var (image, layout) = new PicturePageBuilder().Text(60, 1150).Shadow(new SKRect(760, 0, Width, Height)).Build();

        Assert.Empty(SkiaPictureRegionFinder.Find(image, layout));
    }

    [Fact]
    public void Find_TakesANarrowStripForNoPicture()
    {
        var (image, layout) = new PicturePageBuilder().Text(60, 420).Picture(new SKRect(380, 460, 440, 900)).Text(940, 1150).Build();

        Assert.Empty(SkiaPictureRegionFinder.Find(image, layout));
    }

    [Fact]
    public void Find_FindsNothingOnAPagePhotographedInTheDark()
    {
        var (image, layout) = new PicturePageBuilder().InTheDark().Build();

        Assert.Empty(SkiaPictureRegionFinder.Find(image, layout));
    }

    private static void AssertFinds(PicturePageBuilder page, SKRect expected)
    {
        var (image, layout) = page.Build();

        var region = Assert.Single(SkiaPictureRegionFinder.Find(image, layout));

        AssertNear(expected.Left / Width, region.Left, "left");
        AssertNear(expected.Top / Height, region.Top, "top");
        AssertNear(expected.Right / Width, region.Right, "right");
        AssertNear(expected.Bottom / Height, region.Bottom, "bottom");
    }

    private static void AssertNear(double expected, double actual, string edge)
    {
        Assert.True(Math.Abs(expected - actual) <= Tolerance, $"The {edge} edge is {actual:0.000}, expected {expected:0.000}.");
    }
}
