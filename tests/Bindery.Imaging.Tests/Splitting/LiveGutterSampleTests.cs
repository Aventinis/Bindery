using System.Globalization;
using System.Text;
using Bindery.Core.Splitting;
using Bindery.Imaging.Splitting;
using Bindery.Imaging.Tests.Infrastructure;

namespace Bindery.Imaging.Tests.Splitting;

/// <summary>
/// Checks gutter detection against real photos with hand-measured folds. The photos show book content and
/// never enter the repository, so the test only runs where <see cref="SamplesVariable"/> points to a local
/// folder with a <c>gutters.tsv</c>; everywhere else (including CI) it is skipped.
/// </summary>
public sealed class LiveGutterSampleTests(ITestOutputHelper output)
{
    /// <summary>Environment variable with the folder of the live samples.</summary>
    public const string SamplesVariable = "BINDERY_LIVE_SAMPLES";

    /// <summary>A confident line may lie at most this far from the fold (fraction of the width).</summary>
    private const double FoldTolerance = 0.01;

    /// <summary>At least this share of the photos must get a confident line, or flagging everything would pass.</summary>
    private const double MinConfidentShare = 0.8;

    private readonly SkiaGutterDetector _detector = new();

    [Fact]
    public async Task DetectAsync_PlacesConfidentLinesOnTheFoldOfRealPhotos()
    {
        var directory = Environment.GetEnvironmentVariable(SamplesVariable);
        Assert.SkipWhen(string.IsNullOrEmpty(directory), $"{SamplesVariable} is not set.");

        var samples = LiveGutterSample.Load(directory!);
        var report = new StringBuilder();
        var wrong = 0;
        var confident = 0;

        foreach (var sample in samples)
        {
            var detection = await _detector.DetectAsync(sample.Path, TestContext.Current.CancellationToken);
            var verdict = Judge(sample, detection.SplitX, detection.Confidence);

            confident += detection.Confidence >= CaptureSplit.UncertainBelow ? 1 : 0;
            wrong += verdict.StartsWith("WRONG", StringComparison.Ordinal) ? 1 : 0;
            report.AppendLine(CultureInfo.InvariantCulture, $"{Path.GetFileName(sample.Path)[^12..]}  fold {sample.FoldX:0.000}  found {detection.SplitX:0.000}  conf {detection.Confidence:0.00}  {verdict}  {sample.Note}");
        }

        var confidentShare = (double)confident / samples.Count;
        report.AppendLine(CultureInfo.InvariantCulture, $"{samples.Count} photos: {confident} confident ({confidentShare:P0}), {wrong} wrong");
        output.WriteLine(report.ToString());

        Assert.Equal(0, wrong);
        Assert.True(confidentShare >= MinConfidentShare, $"Only {confidentShare:P0} of the lines are confident.");
    }

    /// <summary>
    /// A confident line must lie in the blank gap between the pages' text and close to the fold; an uncertain
    /// one is flagged for the user and only must not be reported as confident.
    /// </summary>
    private static string Judge(LiveGutterSample sample, double splitX, double confidence)
    {
        var cutsText = splitX <= sample.GapLeft || splitX >= sample.GapRight;
        var nearFold = Math.Abs(splitX - sample.FoldX) <= FoldTolerance;

        if (confidence < CaptureSplit.UncertainBelow)
        {
            return cutsText ? "flagged (would cut text)" : "flagged";
        }

        if (cutsText)
        {
            return "WRONG: cuts text";
        }

        return nearFold ? "ok" : "WRONG: off the fold";
    }
}
