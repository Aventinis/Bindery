using Bindery.Pipeline.Export;
using Bindery.Pipeline.Tests.Infrastructure;

namespace Bindery.Pipeline.Tests.Export;

public sealed class EbookRulesStampTests
{
    [Fact]
    public void From_ListsTheRulesOrderedByName()
    {
        var stamp = EbookRulesStamp.From([new FixedRulesVersion("text", 3), new FixedRulesVersion("content", 1), new FixedRulesVersion("epub", 12)]);

        Assert.Equal("content:1;epub:12;text:3", stamp);
    }

    [Fact]
    public void From_IsEmptyWithoutRules()
    {
        Assert.Equal(string.Empty, EbookRulesStamp.From([]));
    }

    [Fact]
    public void From_MatchesTheValueMigration011GaveExistingEbooks()
    {
        var stamp = EbookRulesStamp.From([new FixedRulesVersion("epub", 1), new FixedRulesVersion("content", 1), new FixedRulesVersion("text", 1)]);

        Assert.Equal("content:1;epub:1;text:1", stamp);
    }
}
