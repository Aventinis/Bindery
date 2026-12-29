using System.Globalization;
using System.Text;
using Bindery.Core.Imaging;
using Bindery.Imaging.Preparation;
using Bindery.Imaging.Tests.Infrastructure;
using Bindery.Imaging.Tests.Splitting;

namespace Bindery.Imaging.Tests.Preparation;

/// <summary>
/// Checks page preparation against real photos with hand-measured paper, text and line slope. The photos show
/// book content and never enter the repository, so the test only runs where
/// <see cref="LiveGutterSampleTests.SamplesVariable"/> points to a local folder with a <c>pages.tsv</c>;
/// everywhere else (including CI) it is skipped.
/// </summary>
public sealed class LivePageSampleTests(ITestOutputHelper output)
{
    /// <summary>The corrected angle may differ this much from the measured slope of the lines.</summary>
    private const double MaxAngleError = 2.5;

    /// <summary>
    /// Text may lie this far outside the area (share of the page's longer edge): the hand-measured points
    /// sit on the outer edge of the letters, a few pixels of the analysed copy.
    /// </summary>
    private const double MaxTextOutside = 0.005;

    /// <summary>
    /// The area may show this much background. A page that is not flat (keystoned, curled) keeps some in its
    /// corners, and so does a blanket as light as paper right next to it.
    /// </summary>
    private const double MaxBackgroundShare = 0.25;

    [Fact]
    public void Analyze_KeepsTheTextAndLeavesTheBackgroundOutOfRealPhotos()
    {
        var directory = Environment.GetEnvironmentVariable(LiveGutterSampleTests.SamplesVariable);
        Assert.SkipWhen(string.IsNullOrEmpty(directory), $"{LiveGutterSampleTests.SamplesVariable} is not set.");
        Assert.SkipUnless(File.Exists(Path.Combine(directory!, LivePageSample.FileName)), $"{LivePageSample.FileName} is missing.");

        var samples = LivePageSample.Load(directory!);
        var report = new StringBuilder();
        var failures = new List<string>();

        foreach (var sample in samples)
        {
            var request = new PagePreparationRequest(sample.Path, sample.Side, sample.SplitX, PagePreparationOptions.ForRecognition);
            var (analysis, size) = SkiaPagePreparer.Analyze(request, TestContext.Current.CancellationToken);
            var judgement = LivePageJudgement.Judge(sample, analysis, size);
            var problems = Problems(judgement);

            failures.AddRange(problems.Select(problem => $"{sample.Name}: {problem}"));
            report.AppendLine(CultureInfo.InvariantCulture, $"{sample.Name}  {Describe(analysis.Skew, judgement)}  {string.Join(", ", problems)}  {sample.Note}");
        }

        report.AppendLine(CultureInfo.InvariantCulture, $"{samples.Count} pages, {failures.Count} problems");
        output.WriteLine(report.ToString());

        Assert.Empty(failures);
    }

    private static List<string> Problems(LivePageJudgement judgement)
    {
        var problems = new List<string>();

        if (judgement.AngleError > MaxAngleError)
        {
            problems.Add("angle off");
        }

        if (judgement.TextOutside > MaxTextOutside)
        {
            problems.Add("cuts text");
        }

        if (judgement.BackgroundShare > MaxBackgroundShare)
        {
            problems.Add("keeps background");
        }

        return problems;
    }

    private static string Describe(SkewEstimate skew, LivePageJudgement judgement)
    {
        var slant = skew.IsReliable ? skew.Degrees.ToString("0.00", CultureInfo.InvariantCulture) : "none";
        var angle = judgement.AngleError is { } error ? error.ToString("0.0", CultureInfo.InvariantCulture) : "-";

        return string.Create(
            CultureInfo.InvariantCulture,
            $"slant {slant,6}  angle error {angle,4}  text outside {judgement.TextOutside:P1}  background {judgement.BackgroundShare:P1}");
    }
}
