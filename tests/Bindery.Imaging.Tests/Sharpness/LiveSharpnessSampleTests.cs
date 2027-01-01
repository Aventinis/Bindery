using System.Globalization;
using System.Text;
using Bindery.Core.Imaging;
using Bindery.Core.Scanning;
using Bindery.Imaging.Sharpness;
using Bindery.Imaging.Tests.Infrastructure;
using Bindery.Imaging.Tests.Splitting;
using SkiaSharp;

namespace Bindery.Imaging.Tests.Sharpness;

/// <summary>
/// Checks the sharpness measurement against real photos: none of the sharp live captures may count as blurry, and
/// copies blurred as much as clearly hurts text recognition must. The photos show book content and never enter the
/// repository, so the test only runs where <see cref="LiveGutterSampleTests.SamplesVariable"/> points to the local
/// folder of the live samples; everywhere else (including CI) it is skipped.
/// </summary>
public sealed class LiveSharpnessSampleTests(ITestOutputHelper output) : IDisposable
{
    /// <summary>Gaussian blur of the copies in pixels of the photo; raised the benchmark's CER from 2.7 % to 4.5 %.</summary>
    private const float HarmfulBlur = 3;

    /// <summary>At least this share of the blurred pages must count as blurry.</summary>
    private const double MinFoundShare = 0.9;

    private const int JpegQuality = 95;

    private readonly TemporaryDirectory _directory = new();
    private readonly SkiaSharpnessMeter _meter = new();

    public void Dispose()
    {
        _directory.Dispose();
    }

    [Fact]
    public async Task MeasureAsync_TellsSharpFromBlurredRealPhotos()
    {
        var directory = Environment.GetEnvironmentVariable(LiveGutterSampleTests.SamplesVariable);
        Assert.SkipWhen(string.IsNullOrEmpty(directory), $"{LiveGutterSampleTests.SamplesVariable} is not set.");

        var report = new StringBuilder();
        var falseAlarms = 0;
        var found = 0;
        var pages = 0;

        foreach (var sample in LiveGutterSample.Load(directory!))
        {
            HorizontalRange[] halves = [new(0, sample.FoldX), new(sample.FoldX, 1)];
            var sharp = await _meter.MeasureAsync(sample.Path, halves, TestContext.Current.CancellationToken);
            var blurred = await _meter.MeasureAsync(WriteBlurredCopy(sample.Path), halves, TestContext.Current.CancellationToken);

            for (var half = 0; half < halves.Length; half++)
            {
                pages++;
                falseAlarms += sharp[half].EdgeWidth > CaptureSharpness.MaxEdgeWidth ? 1 : 0;
                found += blurred[half].EdgeWidth > CaptureSharpness.MaxEdgeWidth ? 1 : 0;
                report.AppendLine(CultureInfo.InvariantCulture, $"{Path.GetFileName(sample.Path)[^12..]} {(half == 0 ? "left " : "right")}  sharp {sharp[half].EdgeWidth:0.00}  blurred {blurred[half].EdgeWidth:0.00}");
            }
        }

        var foundShare = (double)found / pages;
        report.AppendLine(CultureInfo.InvariantCulture, $"{pages} pages: {falseAlarms} sharp ones blurry, {found} blurred ones found ({foundShare:P0})");
        output.WriteLine(report.ToString());

        Assert.Equal(0, falseAlarms);
        Assert.True(foundShare >= MinFoundShare, $"Only {foundShare:P0} of the blurred pages were found.");
    }

    /// <summary>Blurs the stored pixels of the photo and keeps its orientation, like a photo taken out of focus.</summary>
    private string WriteBlurredCopy(string path)
    {
        using var codec = SKCodec.Create(path);
        using var photo = SKBitmap.Decode(codec);
        using var blurred = BlurredImages.Blur(photo, HarmfulBlur, HarmfulBlur);
        var orientation = (ushort)codec.EncodedOrigin;

        return TestImages.WriteJpeg(_directory.Path, blurred, orientation == 1 ? null : orientation);
    }
}
