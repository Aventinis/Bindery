using Bindery.Imaging.Preparation;
using Bindery.Imaging.Tests.Infrastructure;
using SkiaSharp;

namespace Bindery.Imaging.Tests.Preparation;

public sealed class PaperMaskTests
{
    private static readonly SKColor _warmPaper = new(240, 215, 170);

    [Theory]
    [MemberData(nameof(Photos))]
    public void Find_SeparatesThePaperFromTheBackground(SKColor paper, SKColor background, SKColor? pattern)
    {
        var spec = Spec() with { PaperColor = paper, Background = background, PatternColor = pattern };

        var mask = Find(spec);

        Assert.True(mask.IsFound);
        Assert.True(IsPaperAt(mask, 0.5, 0.5), "The middle of the page is not paper.");
        Assert.True(IsPaperAt(mask, 0.25, 0.2), "The page's margin is not paper.");
        Assert.False(IsPaperAt(mask, 0.05, 0.03), "The corner of the photo counts as paper.");
        Assert.False(IsPaperAt(mask, 0.95, 0.97), "The corner of the photo counts as paper.");
    }

    public static TheoryData<SKColor, SKColor, SKColor?> Photos()
    {
        return new TheoryData<SKColor, SKColor, SKColor?>
        {
            { new SKColor(236, 232, 222), new SKColor(70, 58, 48), null },
            { new SKColor(236, 232, 222), new SKColor(150, 150, 150), new SKColor(225, 225, 225) },
            { _warmPaper, new SKColor(90, 90, 90), null },
            { _warmPaper, new SKColor(200, 60, 60), new SKColor(240, 200, 200) },
        };
    }

    [Fact]
    public void Find_KeepsPaperInShadow()
    {
        var mask = Find(Spec() with { LeftLight = 0.55 });

        Assert.True(IsPaperAt(mask, 0.2, 0.5), "The shadowed side of the page is not paper.");
        Assert.False(IsPaperAt(mask, 0.04, 0.5), "The background in the shadow counts as paper.");
    }

    [Fact]
    public void Find_CountsTextAsPaper()
    {
        var mask = Find(Spec());

        // Ink between the lines leaves holes in the paper; they are filled.
        for (var row = mask.Rows / 4; row < mask.Rows * 3 / 4; row++)
        {
            Assert.True(mask[mask.Columns / 2, row], $"Row {row} of the text is not paper.");
        }
    }

    [Fact]
    public void Find_GivesUpForATinyBrightSpot()
    {
        var mask = Find(Spec() with { Paper = new SKRect(0.45f, 0.45f, 0.55f, 0.55f), Content = PageContent.Blank });

        Assert.False(mask.IsFound);
        Assert.True(IsPaperAt(mask, 0.02, 0.02), "Without a page every cell counts as paper.");
    }

    [Fact]
    public void Find_MeasuresThePaperColour()
    {
        var mask = Find(Spec() with { PaperColor = _warmPaper });

        Assert.InRange(mask.Colour.Red, 230, 250);
        Assert.InRange(mask.Colour.Green, 205, 225);
        Assert.InRange(mask.Colour.Blue, 160, 180);
    }

    [Fact]
    public void Whole_CountsEveryPixelAsPaper()
    {
        using var bitmap = PageImages.Draw(Spec());

        var mask = PaperMask.Whole(bitmap);

        Assert.False(mask.IsFound);
        Assert.True(mask.ContainsPixel(0, 0));
        Assert.True(mask.ContainsPixel(bitmap.Width - 1, bitmap.Height - 1));
    }

    private static PageSpec Spec()
    {
        return new PageSpec { Width = 750, Height = 1000, Paper = new SKRect(0.12f, 0.1f, 0.88f, 0.9f), SkewDegrees = 3 };
    }

    private static PaperMask Find(PageSpec spec)
    {
        using var bitmap = PageImages.Draw(spec);

        return PaperMask.Find(bitmap);
    }

    private static bool IsPaperAt(PaperMask mask, double x, double y)
    {
        return mask.ContainsPixel((int)(x * mask.Width), (int)(y * mask.Height));
    }
}
