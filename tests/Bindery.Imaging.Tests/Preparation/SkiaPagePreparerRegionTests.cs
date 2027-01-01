using Bindery.Core.Imaging;
using Bindery.Core.Models;
using Bindery.Imaging.Preparation;
using Bindery.Imaging.Tests.Infrastructure;
using SkiaSharp;

namespace Bindery.Imaging.Tests.Preparation;

/// <summary>Cutting a picture within a text page (#92) from the prepared page.</summary>
public sealed class SkiaPagePreparerRegionTests : IDisposable
{
    private static readonly PictureRegion _region = new(0.25, 0.5, 0.5, 0.25);

    private static readonly PagePreparationOptions _flat = PagePreparationOptions.ForRecognition with
    {
        CropToPage = false,
        Deskew = false,
        Grayscale = false,
        MaxLongEdge = 4000,
    };

    private readonly TemporaryDirectory _directory = new();
    private readonly SkiaPagePreparer _preparer = new();

    public void Dispose()
    {
        _directory.Dispose();
    }

    [Fact]
    public async Task PrepareAsync_WritesOnlyTheRegion()
    {
        var (page, _) = await PrepareAsync(_flat with { Region = _region });

        Assert.Equal(new PixelSize(600, 400), page.Size);
    }

    [Fact]
    public async Task PrepareAsync_CutsTheRegionFromThePreparedPage()
    {
        var (_, whole) = await PrepareAsync(_flat);
        var (_, part) = await PrepareAsync(_flat with { Region = _region });

        using (whole)
        using (part)
        {
            foreach (var (x, y) in new[] { (10, 10), (300, 200), (590, 390) })
            {
                var expected = whole.GetPixel(x + 300, y + 800);
                var actual = part.GetPixel(x, y);

                Assert.True(Distance(expected, actual) < 40, $"Pixel ({x}, {y}) is {actual}, expected {expected}.");
            }
        }
    }

    [Fact]
    public async Task PrepareAsync_AppliesTheSizeLimitToTheRegion()
    {
        var (page, _) = await PrepareAsync(_flat with { Region = _region, MaxLongEdge = 300 });

        Assert.Equal(new PixelSize(300, 200), page.Size);
    }

    [Fact]
    public async Task PrepareAsync_KeepsARegionReachingPastThePageWithinIt()
    {
        var (page, _) = await PrepareAsync(_flat with { Region = new PictureRegion(0.5, 0.75, 0.8, 0.5) });

        Assert.Equal(new PixelSize(600, 400), page.Size);
    }

    private static int Distance(SKColor first, SKColor second)
    {
        return Math.Abs(first.Red - second.Red) + Math.Abs(first.Green - second.Green) + Math.Abs(first.Blue - second.Blue);
    }

    private async Task<(PreparedPage Page, SKBitmap Prepared)> PrepareAsync(PagePreparationOptions options)
    {
        var path = PageImages.WriteJpeg(_directory.Path, new PageSpec());
        var request = new PagePreparationRequest(path, PageSide.Single, null, options);
        using var output = new MemoryStream();

        var page = await _preparer.PrepareAsync(request, output, TestContext.Current.CancellationToken);

        return (page, TestImages.Decode(output.ToArray()));
    }
}
