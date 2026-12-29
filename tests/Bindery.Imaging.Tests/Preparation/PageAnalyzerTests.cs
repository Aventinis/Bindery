using Bindery.Core.Imaging;
using Bindery.Imaging.Preparation;
using Bindery.Imaging.Tests.Infrastructure;
using SkiaSharp;

namespace Bindery.Imaging.Tests.Preparation;

public sealed class PageAnalyzerTests
{
    /// <summary>The analysis runs on a copy of this size, like the one the preparer decodes.</summary>
    private const int Width = 750;

    private const int Height = 1000;

    /// <summary>
    /// Allowed distance of the area's corners from the paper, in pixels (three cells): a pattern next to the
    /// page that is as light as paper passes for text close to it.
    /// </summary>
    private const float PaperTolerance = 24;

    /// <summary>Allowed distance of the text from the area, in pixels.</summary>
    private const float TextTolerance = 2;

    /// <summary>Allowed distance from the true slant, in degrees.</summary>
    private const double SkewTolerance = 0.5;

    private static readonly SKColor _greyCloth = new(150, 150, 150);
    private static readonly SKColor _lightKnit = new(225, 225, 225);

    [Fact]
    public void Analyze_PutsTheTextOnThePaperIntoTheArea()
    {
        var spec = Spec();

        var analysis = Analyze(spec);

        AssertHoldsTheText(analysis.Area, spec);
        AssertLiesOnThePaper(analysis.Area, spec);
    }

    [Theory]
    [MemberData(nameof(Backgrounds))]
    public void Analyze_LeavesTheBackgroundOut(SKColor background, SKColor? pattern)
    {
        var spec = Spec() with { Background = background, PatternColor = pattern, SkewDegrees = 4 };

        var analysis = Analyze(spec);

        Assert.True(analysis.Skew.IsReliable);
        Assert.InRange(analysis.Skew.Degrees, 4 - SkewTolerance, 4 + SkewTolerance);
        AssertHoldsTheText(analysis.Area, spec);
        AssertLiesOnThePaper(analysis.Area, spec);
    }

    public static TheoryData<SKColor, SKColor?> Backgrounds()
    {
        return new TheoryData<SKColor, SKColor?>
        {
            { new SKColor(70, 58, 48), _lightKnit },
            { _greyCloth, null },
            { _greyCloth, _lightKnit },
            { new SKColor(200, 60, 60), new SKColor(240, 200, 200) },
        };
    }

    [Fact]
    public void Analyze_FindsWarmPaper()
    {
        var spec = Spec() with { PaperColor = new SKColor(240, 215, 170), Background = new SKColor(90, 90, 90) };

        var analysis = Analyze(spec);

        AssertHoldsTheText(analysis.Area, spec);
        AssertLiesOnThePaper(analysis.Area, spec);
    }

    [Fact]
    public void Analyze_KeepsTextInShadow()
    {
        var spec = Spec() with { LeftLight = 0.55, SkewDegrees = -3 };

        var analysis = Analyze(spec);

        Assert.True(analysis.Skew.IsReliable);
        AssertHoldsTheText(analysis.Area, spec);
        AssertLiesOnThePaper(analysis.Area, spec);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(-10)]
    [InlineData(18)]
    [InlineData(-18)]
    public void Analyze_KeepsAllTextOfAStronglyTurnedPage(double degrees)
    {
        var spec = Spec() with { Paper = new SKRect(0.2f, 0.18f, 0.8f, 0.82f), SkewDegrees = degrees };

        var analysis = Analyze(spec);

        Assert.True(analysis.Skew.IsReliable);
        Assert.InRange(analysis.Skew.Degrees, degrees - SkewTolerance, degrees + SkewTolerance);
        AssertHoldsTheText(analysis.Area, spec);
        AssertLiesOnThePaper(analysis.Area, spec);
    }

    [Fact]
    public void Analyze_DoesNotTrustASlantBeyondTheLimit()
    {
        var spec = Spec() with { Paper = new SKRect(0.25f, 0.22f, 0.75f, 0.78f), SkewDegrees = 25 };

        var analysis = Analyze(spec);

        Assert.False(analysis.Skew.IsReliable);
        Assert.Equal(0, analysis.Area.Degrees);
    }

    [Fact]
    public void Analyze_TakesTheWholePaperOfABlankPage()
    {
        var spec = Spec() with { Content = PageContent.Blank };

        var analysis = Analyze(spec);

        Assert.False(analysis.Skew.IsReliable);
        AssertLiesOnThePaper(analysis.Area, spec);
        Assert.InRange(analysis.Area.Size.Width, (spec.Paper.Width * Width) - PaperTolerance, (spec.Paper.Width * Width) + PaperTolerance);
        Assert.InRange(analysis.Area.Size.Height, (spec.Paper.Height * Height) - PaperTolerance, (spec.Paper.Height * Height) + PaperTolerance);
    }

    [Fact]
    public void Analyze_KeepsTheTextWhenThePaperFillsTheImage()
    {
        var spec = Spec() with { Paper = new SKRect(0, 0, 1, 1) };

        var analysis = Analyze(spec);

        AssertHoldsTheText(analysis.Area, spec);
        AssertLiesOnThePaper(analysis.Area, spec);
    }

    [Fact]
    public void Analyze_KeepsTheWholeImageForATinyBrightSpot()
    {
        var spec = Spec() with { Paper = new SKRect(0.45f, 0.45f, 0.55f, 0.55f), Content = PageContent.Blank };

        var analysis = Analyze(spec);

        AssertIsTheWholeImage(analysis.Area);
    }

    [Fact]
    public void Analyze_KeepsTheWholeImageWhenCroppingIsOff()
    {
        var options = PagePreparationOptions.ForRecognition with { CropToPage = false, Deskew = false };

        var analysis = Analyze(Spec(), options);

        AssertIsTheWholeImage(analysis.Area);
    }

    [Fact]
    public void Analyze_MeasuresThePaperColour()
    {
        var analysis = Analyze(Spec() with { PaperColor = new SKColor(240, 215, 170) });

        Assert.InRange(analysis.Paper.Red, 230, 250);
        Assert.InRange(analysis.Paper.Green, 205, 225);
        Assert.InRange(analysis.Paper.Blue, 160, 180);
    }

    private static PageSpec Spec()
    {
        return new PageSpec { Width = Width, Height = Height, Paper = new SKRect(0.12f, 0.1f, 0.88f, 0.9f) };
    }

    private static PageAnalysis Analyze(PageSpec spec, PagePreparationOptions? options = null)
    {
        using var bitmap = PageImages.Draw(spec);

        return PageAnalyzer.Analyze(bitmap, options ?? PagePreparationOptions.ForRecognition);
    }

    private static void AssertHoldsTheText(PageArea area, PageSpec spec)
    {
        foreach (var corner in PageImages.TextCorners(spec))
        {
            var inArea = area.ToArea(corner);

            Assert.InRange(inArea.X, -TextTolerance, area.Size.Width + TextTolerance);
            Assert.InRange(inArea.Y, -TextTolerance, area.Size.Height + TextTolerance);
        }
    }

    /// <summary>Every corner of the area lies on the paper: no background beyond the tolerance.</summary>
    private static void AssertLiesOnThePaper(PageArea area, PageSpec spec)
    {
        var paper = PageImages.PaperCorners(spec);
        var turnBack = SKMatrix.CreateRotationDegrees((float)spec.SkewDegrees, (paper[0].X + paper[2].X) / 2, (paper[0].Y + paper[2].Y) / 2);
        var upright = turnBack.MapPoints(paper);
        var bounds = SKRect.Inflate(new SKRect(upright[0].X, upright[0].Y, upright[2].X, upright[2].Y), PaperTolerance, PaperTolerance);
        SKPoint[] corners =
        [
            new(0, 0),
            new(area.Size.Width, 0),
            new(area.Size.Width, area.Size.Height),
            new(0, area.Size.Height),
        ];

        foreach (var corner in corners)
        {
            var onPaper = turnBack.MapPoint(area.FromArea(corner));

            Assert.True(bounds.Contains(onPaper), $"The area's corner {onPaper} lies outside the paper {bounds}.");
        }
    }

    private static void AssertIsTheWholeImage(PageArea area)
    {
        Assert.Equal(0, area.Degrees);
        Assert.Equal(new SKSize(Width, Height), area.Size);
        Assert.Equal(new SKPoint(Width / 2f, Height / 2f), area.Centre);
    }
}
