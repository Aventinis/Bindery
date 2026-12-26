using Bindery.Text.PostProcessing;

namespace Bindery.Text.Tests.PostProcessing;

public sealed class BookVocabularyTests
{
    [Fact]
    public void Count_IgnoresCaseAndPunctuation()
    {
        var vocabulary = BookVocabulary.From(["‘Lantern,’ he said. A lantern!", "(lantern)"]);

        Assert.Equal(3, vocabulary.Count("lantern"));
        Assert.Equal(3, vocabulary.Count("LANTERN."));
    }

    [Fact]
    public void Count_KeepsHyphensInsideAWord()
    {
        var vocabulary = BookVocabulary.From(["a well-known face"]);

        Assert.Equal(1, vocabulary.Count("well-known"));
        Assert.Equal(0, vocabulary.Count("wellknown"));
    }

    [Fact]
    public void Count_LeavesOutTheBrokenWordAtTheEndOfALine()
    {
        var vocabulary = BookVocabulary.From(["it was after-", "noon"]);

        Assert.Equal(0, vocabulary.Count("after"));
        Assert.Equal(1, vocabulary.Count("noon"));
    }

    [Fact]
    public void Count_IsZeroForAnUnknownWord()
    {
        Assert.Equal(0, BookVocabulary.From([]).Count("anything"));
    }
}
