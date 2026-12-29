using Bindery.Core.Imaging;
using Bindery.Core.Models;
using Bindery.Imaging.Analysis;
using Bindery.Imaging.Preparation;
using Bindery.Imaging.Tests.Infrastructure;
using SkiaSharp;

namespace Bindery.Imaging.Tests.Preparation;

public sealed class SkiaPagePreparerTests : IDisposable
{
    /// <summary>Allowed distance from the true slant, in degrees.</summary>
    private const double SkewTolerance = 0.3;

    private readonly TemporaryDirectory _directory = new();
    private readonly SkiaPagePreparer _preparer = new();

    public void Dispose()
    {
        _directory.Dispose();
    }

    [Theory]
    [InlineData(-10)]
    [InlineData(-5)]
    [InlineData(-2)]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(10)]
    public async Task PrepareAsync_MeasuresTheSlantOfTheText(double degrees)
    {
        var (page, _) = await PrepareAsync(new PageSpec { SkewDegrees = degrees });

        Assert.True(page.IsSkewReliable);
        Assert.InRange(page.SkewDegrees, degrees - SkewTolerance, degrees + SkewTolerance);
    }

    [Fact]
    public async Task PrepareAsync_MeasuresTheSlantInUnevenLight()
    {
        var (page, _) = await PrepareAsync(new PageSpec { SkewDegrees = -4, LeftLight = 0.55 });

        Assert.True(page.IsSkewReliable);
        Assert.InRange(page.SkewDegrees, -4 - SkewTolerance, -4 + SkewTolerance);
    }

    [Fact]
    public async Task PrepareAsync_KeepsPaperInShadow()
    {
        // The paper's left half lies in shadow but is still far brighter than the background. Without text the
        // whole paper is the page.
        var spec = new PageSpec { Paper = new SKRect(0.1f, 0.1f, 0.9f, 0.9f), LeftLight = 0.55, Content = PageContent.Blank };

        var (page, _) = await PrepareAsync(spec, Options() with { Deskew = false });

        Assert.InRange(page.Size.Width, spec.Width * 0.77, spec.Width * 0.82);
    }

    [Fact]
    public async Task PrepareAsync_StraightensTheText()
    {
        var (_, prepared) = await PrepareAsync(new PageSpec { SkewDegrees = 5 }, Options() with { CropToPage = false });

        using (prepared)
        {
            var whole = new SKRectI(0, 0, prepared.Width, prepared.Height);
            var remaining = SkewEstimator.Estimate(Ink(prepared), PaperMask.Whole(prepared), whole);

            Assert.True(remaining.IsReliable);
            Assert.InRange(remaining.Degrees, -SkewTolerance, SkewTolerance);
        }
    }

    [Theory]
    [InlineData(PageContent.Picture)]
    [InlineData(PageContent.Blank)]
    public async Task PrepareAsync_DoesNotTurnPagesWithoutLines(PageContent content)
    {
        var (page, _) = await PrepareAsync(new PageSpec { Content = content, SkewDegrees = 4 });

        Assert.False(page.IsSkewReliable);
        Assert.Equal(0, page.SkewDegrees);
    }

    [Fact]
    public async Task PrepareAsync_CropsTheBackground()
    {
        var spec = new PageSpec { Paper = new SKRect(0.2f, 0.15f, 0.8f, 0.9f) };

        var (page, prepared) = await PrepareAsync(spec, Options() with { Deskew = false });

        using (prepared)
        {
            // At least the text (inset by a tenth of the paper's width), at most the paper.
            Assert.InRange(page.Size.Width, spec.Width * 0.48, spec.Width * 0.6);
            Assert.InRange(page.Size.Height, spec.Height * 0.66, spec.Height * 0.75);
            Assert.True(IsPaper(prepared.GetPixel(2, 2)), "The corner still shows background.");
            Assert.True(IsPaper(prepared.GetPixel(prepared.Width - 3, prepared.Height - 3)), "The corner still shows background.");
        }
    }

    [Fact]
    public async Task PrepareAsync_KeepsThePhotoWhenCroppingIsOff()
    {
        var (page, prepared) = await PrepareAsync(new PageSpec(), Options() with { CropToPage = false, Deskew = false });

        using (prepared)
        {
            Assert.Equal(new PixelSize(1200, 1600), page.Size);
            Assert.False(IsPaper(prepared.GetPixel(2, 2)), "The background is missing.");
        }
    }

    [Fact]
    public async Task PrepareAsync_FillsUncoveredCornersWithPaper()
    {
        var spec = new PageSpec { SkewDegrees = 8 };

        var (_, prepared) = await PrepareAsync(spec);

        using (prepared)
        {
            Assert.True(IsPaper(prepared.GetPixel(1, 1)), "A turned corner is not filled with paper.");
        }
    }

    [Fact]
    public async Task PrepareAsync_WritesGrayscale()
    {
        var (_, prepared) = await PrepareAsync(new PageSpec { PaperColor = new SKColor(240, 220, 180) });

        using (prepared)
        {
            var pixel = prepared.GetPixel(prepared.Width / 2, 5);

            Assert.Equal(pixel.Red, pixel.Green);
            Assert.Equal(pixel.Green, pixel.Blue);
        }
    }

    [Fact]
    public async Task PrepareAsync_KeepsColourWhenGrayscaleIsOff()
    {
        var spec = new PageSpec { PaperColor = new SKColor(240, 210, 160) };

        var (_, prepared) = await PrepareAsync(spec, Options() with { Grayscale = false });

        using (prepared)
        {
            var pixel = prepared.GetPixel(prepared.Width / 2, 5);

            Assert.True(pixel.Red - pixel.Blue > 50, $"The paper colour was lost: {pixel}.");
        }
    }

    [Fact]
    public async Task PrepareAsync_ScalesTheLongerEdgeDown()
    {
        var spec = new PageSpec { Width = 1500, Height = 2400 };

        var (page, _) = await PrepareAsync(spec, Options() with { CropToPage = false, Deskew = false, MaxLongEdge = 1000 });

        Assert.Equal(new PixelSize(625, 1000), page.Size);
    }

    [Fact]
    public async Task PrepareAsync_UsesTheLimitForThePageNotForThePhoto()
    {
        // The page covers only part of a large photo: it still gets the whole size limit.
        var spec = new PageSpec { Width = 4000, Height = 3000, Paper = new SKRect(0.2f, 0.1f, 0.8f, 0.9f), Content = PageContent.Blank };

        var (page, _) = await PrepareAsync(spec, Options() with { Deskew = false });

        Assert.Equal(2048, Math.Max(page.Size.Width, page.Size.Height));
    }

    [Fact]
    public async Task PrepareAsync_KeepsTheFullResolutionOfASmallPage()
    {
        var spec = new PageSpec { Width = 4000, Height = 3000, Paper = new SKRect(0.3f, 0.2f, 0.7f, 0.8f), Content = PageContent.Blank };

        var (page, _) = await PrepareAsync(spec, Options() with { Deskew = false });

        Assert.InRange(page.Size.Width, 1560, 1640);
        Assert.InRange(page.Size.Height, 1760, 1840);
    }

    [Fact]
    public async Task PrepareAsync_NeverEnlarges()
    {
        var (page, _) = await PrepareAsync(new PageSpec(), Options() with { CropToPage = false, Deskew = false, MaxLongEdge = 4000 });

        Assert.Equal(new PixelSize(1200, 1600), page.Size);
    }

    [Theory]
    [InlineData(PageSide.Left)]
    [InlineData(PageSide.Right)]
    public async Task PrepareAsync_RequiresASplitForHalfPages(PageSide side)
    {
        var path = PageImages.WriteJpeg(_directory.Path, new PageSpec());
        var request = new PagePreparationRequest(path, side, null, Options());

        await Assert.ThrowsAsync<ArgumentException>(() => _preparer.PrepareAsync(request, Stream.Null, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task PrepareAsync_RejectsAMissingFile()
    {
        var request = new PagePreparationRequest(Path.Combine(_directory.Path, "missing.jpg"), PageSide.Single, null, Options());

        await Assert.ThrowsAsync<FileNotFoundException>(() => _preparer.PrepareAsync(request, Stream.Null, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task PrepareAsync_RejectsAFileThatIsNotAnImage()
    {
        var path = Path.Combine(_directory.Path, "notes.jpg");
        await File.WriteAllTextAsync(path, "not an image", TestContext.Current.CancellationToken);
        var request = new PagePreparationRequest(path, PageSide.Single, null, Options());

        await Assert.ThrowsAsync<InvalidDataException>(() => _preparer.PrepareAsync(request, Stream.Null, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task PrepareAsync_PreparesOneHalfOfADoublePage()
    {
        var path = DoublePageImages.WriteJpeg(_directory.Path, new DoublePageSpec { GutterX = 0.45 });
        var request = new PagePreparationRequest(path, PageSide.Right, 0.45, Options() with { CropToPage = false, Deskew = false });
        using var output = new MemoryStream();

        var page = await _preparer.PrepareAsync(request, output, TestContext.Current.CancellationToken);

        Assert.Equal(new PixelSize(880, 1100), page.Size);
    }

    private static PagePreparationOptions Options()
    {
        return PagePreparationOptions.ForRecognition;
    }

    private static bool IsPaper(SKColor color)
    {
        return color.Red > 180 && color.Green > 180 && color.Blue > 150;
    }

    private static InkMask Ink(SKBitmap bitmap)
    {
        return InkMask.Create(LuminanceImage.FromBitmap(bitmap));
    }

    private async Task<(PreparedPage Page, SKBitmap Prepared)> PrepareAsync(PageSpec spec, PagePreparationOptions? options = null)
    {
        var path = PageImages.WriteJpeg(_directory.Path, spec);
        var request = new PagePreparationRequest(path, PageSide.Single, null, options ?? Options());
        using var output = new MemoryStream();

        var page = await _preparer.PrepareAsync(request, output, TestContext.Current.CancellationToken);

        return (page, TestImages.Decode(output.ToArray()));
    }
}
