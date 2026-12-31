using Bindery.Core.Text;
using Bindery.Text.PostProcessing;

namespace Bindery.Text.Tests.PostProcessing;

public sealed class RecognizedLineMatchTests
{
    private static readonly TextLine[] _recognized =
    [
        Lines.At("THE SILVER LAKE", 1, indent: 10, rightGap: 10),
        Lines.Indented("The boat drifted slowly towards the", block: 2),
        Lines.Full("shore and stopped in the soft sand", block: 2),
        Lines.Short("at last.", block: 2),
        Lines.At("23", 3, indent: 14, rightGap: 14),
    ];

    [Fact]
    public void Match_TakesTheMetricsOfUnchangedLines()
    {
        var metrics = Match("THE SILVER LAKE", "The boat drifted slowly towards the", "shore and stopped in the soft sand", "at last.", "23");

        Assert.Equal(_recognized.Select(line => line.Metrics), metrics);
    }

    [Fact]
    public void Match_FindsALineWhoseMisreadingTheUserCorrected()
    {
        var metrics = Match("THE SILVER LAKE", "The boat drifted slowly towards tlie", "shore and stopped in the soft sand");

        Assert.Equal(_recognized[1].Metrics, metrics[1]);
    }

    [Fact]
    public void Match_SkipsALineTheUserInserted()
    {
        var metrics = Match("The boat drifted slowly towards the", "a line the user added by hand", "shore and stopped in the soft sand", "at last.");

        Assert.Equal([_recognized[1].Metrics, null, _recognized[2].Metrics, _recognized[3].Metrics], metrics);
    }

    [Fact]
    public void Match_SkipsARecognizedLineTheUserDeleted()
    {
        var metrics = Match("The boat drifted slowly towards the", "at last.", "23");

        Assert.Equal([_recognized[1].Metrics, _recognized[3].Metrics, _recognized[4].Metrics], metrics);
    }

    [Fact]
    public void Match_RequiresLinesWithoutLettersToBeEqual()
    {
        Assert.Equal([_recognized[3].Metrics, _recognized[4].Metrics], Match("at last.", "23"));
        Assert.Equal([_recognized[3].Metrics, null], Match("at last.", "24"));
    }

    [Fact]
    public void Match_LeavesARewrittenLineWithoutMetrics()
    {
        Assert.Equal([null], Match("Something else entirely happened here"));
    }

    [Theory]
    [InlineData("damson", true)]
    [InlineData("hazelnut", false)]
    public void Match_LooksOnlyAFewLinesAhead(string text, bool matches)
    {
        string[] fruits = ["apple", "banana", "cherry", "damson", "elderberry", "fig", "grape", "hazelnut"];
        var recognized = fruits.Select(fruit => Lines.Full(fruit)).ToList();

        var metrics = RecognizedLineMatch.Match([Lines.Plain(text)], recognized);

        Assert.Equal(matches, metrics[0] is not null);
    }

    private static TextLineMetrics?[] Match(params string[] edited)
    {
        return RecognizedLineMatch.Match([.. edited.Select(text => Lines.Plain(text))], _recognized);
    }
}
