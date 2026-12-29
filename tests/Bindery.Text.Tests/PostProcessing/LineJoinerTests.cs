using Bindery.Text.PostProcessing;

namespace Bindery.Text.Tests.PostProcessing;

public sealed class LineJoinerTests
{
    private static readonly BookVocabulary _empty = BookVocabulary.From([]);

    [Fact]
    public void Join_JoinsLinesWithASpace()
    {
        Assert.Equal("The rain kept falling all night long.", LineJoiner.Join(["The rain kept falling", "all night long."], _empty));
    }

    [Fact]
    public void Join_JoinsAWordBrokenAtASyllable()
    {
        Assert.Equal("a quiet afternoon", LineJoiner.Join(["a quiet after-", "noon"], _empty));
    }

    [Fact]
    public void Join_JoinsAGermanWordBrokenAtASyllable()
    {
        Assert.Equal("die Haustür war offen", LineJoiner.Join(["die Haus-", "tür war offen"], _empty));
    }

    [Fact]
    public void Join_KeepsTheHyphenBeforeACapital()
    {
        Assert.Equal("the East-West railway", LineJoiner.Join(["the East-", "West railway"], _empty));
    }

    [Fact]
    public void Join_KeepsTheHyphenBeforeADigit()
    {
        Assert.Equal("the type-2 engine", LineJoiner.Join(["the type-", "2 engine"], _empty));
    }

    [Fact]
    public void Join_KeepsTheHyphenOfAWordThatAlreadyHoldsOne()
    {
        Assert.Equal("her mother-in-law smiled", LineJoiner.Join(["her mother-in-", "law smiled"], _empty));
    }

    [Theory]
    [InlineData("Vor-", "und Nachteile", "Vor- und Nachteile")]
    [InlineData("Ein-", "oder Ausgang", "Ein- oder Ausgang")]
    [InlineData("pre-", "and post-war", "pre- and post-war")]
    public void Join_KeepsTheSpaceAfterAHyphenStandingForALeftOutPart(string first, string second, string expected)
    {
        Assert.Equal(expected, LineJoiner.Join([first, second], _empty));
    }

    [Fact]
    public void Join_KeepsTheHyphenTheBookUsesElsewhere()
    {
        var vocabulary = BookVocabulary.From(["They walked the north-south road again.", "The north-south line was closed."]);

        Assert.Equal("on the north-south road", LineJoiner.Join(["on the north-", "south road"], vocabulary));
    }

    [Fact]
    public void Join_JoinsWhenTheBookSpellsTheWordWithoutHyphenMoreOften()
    {
        var vocabulary = BookVocabulary.From(["Her email came late.", "Another email, then an e-mail."]);

        Assert.Equal("an email arrived", LineJoiner.Join(["an e-", "mail arrived"], vocabulary));
    }

    [Theory]
    [InlineData("‐")]
    [InlineData("‑")]
    public void Join_TreatsOtherHyphenCharactersLikeTheHyphen(string hyphen)
    {
        Assert.Equal("a quiet afternoon", LineJoiner.Join(["a quiet after" + hyphen, "noon"], _empty));
    }

    [Theory]
    [InlineData("\u00AD")]
    [InlineData("¬")]
    public void Join_AlwaysJoinsASoftHyphen(string hyphen)
    {
        Assert.Equal("the Ostsee", LineJoiner.Join(["the Ost" + hyphen, "see"], _empty));
    }

    [Theory]
    [InlineData("He waited –", "then he left.", "He waited – then he left.")]
    [InlineData("He waited —", "then he left.", "He waited — then he left.")]
    [InlineData("pages 10 -", "12 are missing", "pages 10 - 12 are missing")]
    public void Join_KeepsTheSpaceAfterADash(string first, string second, string expected)
    {
        Assert.Equal(expected, LineJoiner.Join([first, second], _empty));
    }

    [Fact]
    public void Join_HandlesPunctuationAroundTheBrokenWord()
    {
        Assert.Equal("‘Wonderful,’ she said.", LineJoiner.Join(["‘Wonder-", "ful,’ she said."], _empty));
    }

    [Fact]
    public void Join_SkipsEmptyLinesAndTrimsSpaces()
    {
        Assert.Equal("one two", LineJoiner.Join(["  one ", "", "two  "], _empty));
    }

    [Fact]
    public void Join_ReturnsAnEmptyTextForNoLines()
    {
        Assert.Equal(string.Empty, LineJoiner.Join([], _empty));
    }
}
