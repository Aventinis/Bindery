using Bindery.Core.Imaging;
using Bindery.Imaging.Preparation;
using Bindery.Imaging.Tests.Infrastructure;
using SkiaSharp;

namespace Bindery.Imaging.Tests.Preparation;

/// <summary>
/// Cutting a picture across a double page (#102) from a synthetic 1600 × 1000 photo, split at 800. A red picture
/// runs across the fold from x 300 to 1300 and y 500 to 900; on the left page it reaches higher, with a blue part from
/// y 320. On the right page a black block of "text" stands above the picture, beside that blue part.
/// </summary>
public sealed class SkiaSpreadPictureRendererTests : IDisposable
{
    private const double SplitX = 0.5;

    /// <summary>Photo x 300–760, y 300–900: the finder stops short of the fold.</summary>
    private static readonly PictureRegion _leftHalf = new(0.375, 0.3, 0.575, 0.6);

    /// <summary>Photo x 840–1300, y 500–900.</summary>
    private static readonly PictureRegion _rightHalf = new(0.05, 0.5, 0.575, 0.4);

    private static readonly PagePreparationOptions _flat = PagePreparationOptions.ForRecognition with
    {
        CropToPage = false,
        Deskew = false,
        Grayscale = false,
        MaxLongEdge = 4000,
    };

    private readonly TemporaryDirectory _directory = new();
    private readonly SkiaSpreadPictureRenderer _renderer = new();

    public void Dispose()
    {
        _directory.Dispose();
    }

    [Fact]
    public async Task RenderAsync_WritesBothHalvesAsOnePicture()
    {
        var (size, picture) = await RenderAsync(_flat);

        using (picture)
        {
            Assert.Equal(new PixelSize(1000, 600), size);
            Assert.True(TestImages.IsRed(picture.GetPixel(100, 500)), "The left half is missing.");
            Assert.True(TestImages.IsRed(picture.GetPixel(900, 500)), "The right half is missing.");
        }
    }

    [Fact]
    public async Task RenderAsync_KeepsTheStripAlongTheFold()
    {
        var (_, picture) = await RenderAsync(_flat);

        using (picture)
        {
            foreach (var x in new[] { 470, 500, 530 })
            {
                Assert.True(TestImages.IsRed(picture.GetPixel(x, 400)), $"The fold is missing at x {x}: {picture.GetPixel(x, 400)}.");
            }
        }
    }

    [Fact]
    public async Task RenderAsync_LeavesOutWhatStandsBesideTheShorterHalf()
    {
        var (_, picture) = await RenderAsync(_flat);

        using (picture)
        {
            Assert.True(TestImages.IsBlue(picture.GetPixel(200, 80)), "The higher part of the left half is missing.");
            Assert.True(IsPaper(picture.GetPixel(750, 80)), $"The text beside the right half shows: {picture.GetPixel(750, 80)}.");
        }
    }

    [Fact]
    public async Task RenderAsync_AppliesTheSizeLimitToTheWholePicture()
    {
        var (size, picture) = await RenderAsync(_flat with { MaxLongEdge = 500 });

        using (picture)
        {
            Assert.Equal(new PixelSize(500, 300), size);
        }
    }

    [Fact]
    public async Task RenderAsync_WritesGreyWhenAsked()
    {
        var (_, picture) = await RenderAsync(_flat with { Grayscale = true });

        using (picture)
        {
            var colour = picture.GetPixel(100, 500);
            Assert.True(Math.Abs(colour.Red - colour.Blue) < 10, $"The picture is not grey: {colour}.");
        }
    }

    [Fact]
    public async Task RenderAsync_ThrowsWhenTheHalvesDoNotMeetAtTheFold()
    {
        var path = WritePhoto();
        var request = new SpreadPictureRequest(path, SplitX, new PictureRegion(1, 0.3, 0.2, 0.6), _rightHalf, _flat);
        using var output = new MemoryStream();

        await Assert.ThrowsAsync<InvalidDataException>(
            () => _renderer.RenderAsync(request, output, TestContext.Current.CancellationToken));
    }

    private static bool IsPaper(SKColor color)
    {
        return color.Red > 200 && color.Green > 200 && color.Blue > 200;
    }

    private async Task<(PixelSize Size, SKBitmap Picture)> RenderAsync(PagePreparationOptions options)
    {
        var request = new SpreadPictureRequest(WritePhoto(), SplitX, _leftHalf, _rightHalf, options);
        using var output = new MemoryStream();

        var size = await _renderer.RenderAsync(request, output, TestContext.Current.CancellationToken);

        return (size, TestImages.Decode(output.ToArray()));
    }

    private string WritePhoto()
    {
        using var photo = new SKBitmap(1600, 1000);

        using (var canvas = new SKCanvas(photo))
        using (var red = new SKPaint { Color = new SKColor(210, 30, 30) })
        using (var blue = new SKPaint { Color = new SKColor(30, 30, 210) })
        using (var black = new SKPaint { Color = new SKColor(20, 20, 20) })
        {
            canvas.Clear(new SKColor(240, 238, 232));
            canvas.DrawRect(new SKRect(300, 500, 1300, 900), red);
            canvas.DrawRect(new SKRect(320, 320, 700, 480), blue);
            canvas.DrawRect(new SKRect(900, 320, 1200, 450), black);
        }

        return TestImages.WriteJpeg(_directory.Path, photo);
    }
}
