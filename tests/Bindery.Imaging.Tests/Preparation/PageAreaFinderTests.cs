using Bindery.Imaging.Analysis;
using Bindery.Imaging.Preparation;
using Bindery.Imaging.Tests.Infrastructure;
using SkiaSharp;

namespace Bindery.Imaging.Tests.Preparation;

public sealed class PageAreaFinderTests
{
    /// <summary>Allowed distance from the true paper edge, in pixels.</summary>
    private const int Tolerance = 4;

    [Fact]
    public void Find_ReturnsThePaper()
    {
        var spec = new PageSpec { Width = 600, Height = 800, Paper = new SKRect(0.1f, 0.2f, 0.8f, 0.9f) };

        var area = Find(spec);

        Assert.InRange(area.Left, 60 - Tolerance, 60 + Tolerance);
        Assert.InRange(area.Top, 160 - Tolerance, 160 + Tolerance);
        Assert.InRange(area.Right, 480 - Tolerance, 480 + Tolerance);
        Assert.InRange(area.Bottom, 720 - Tolerance, 720 + Tolerance);
    }

    [Fact]
    public void Find_KeepsPaperThatDarkensTowardsTheEdge()
    {
        var spec = new PageSpec { Width = 600, Height = 800, Paper = new SKRect(0.1f, 0.1f, 0.9f, 0.9f), LeftLight = 0.5 };

        var area = Find(spec);

        Assert.InRange(area.Left, 60 - Tolerance, 60 + Tolerance);
        Assert.InRange(area.Right, 540 - Tolerance, 540 + Tolerance);
    }

    [Fact]
    public void Find_KeepsTheWholeImageWhenThePaperFillsIt()
    {
        var spec = new PageSpec { Width = 600, Height = 800, Paper = new SKRect(0, 0, 1, 1) };

        Assert.Equal(new SKRectI(0, 0, 600, 800), Find(spec));
    }

    [Fact]
    public void Find_KeepsTheWholeImageForATinyBrightSpot()
    {
        var spec = new PageSpec { Width = 600, Height = 800, Paper = new SKRect(0.45f, 0.45f, 0.55f, 0.55f) };

        Assert.Equal(new SKRectI(0, 0, 600, 800), Find(spec));
    }

    private static SKRectI Find(PageSpec spec)
    {
        using var bitmap = PageImages.Draw(spec);

        return PageAreaFinder.Find(LuminanceImage.FromBitmap(bitmap));
    }
}
