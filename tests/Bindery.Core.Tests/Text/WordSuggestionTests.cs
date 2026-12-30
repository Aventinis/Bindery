using Bindery.Core.Text;

namespace Bindery.Core.Tests.Text;

public sealed class WordSuggestionTests
{
    private static readonly WordSuggestion _suggestion = new("Madchen", "Mädchen");

    [Theory]
    [InlineData("Das Madchen lief.")]
    [InlineData("„Madchen!“")]
    [InlineData("Madchen")]
    [InlineData("eins\nMadchen,\nzwei")]
    public void IsIn_FindsTheWholeWord(string text)
    {
        Assert.True(_suggestion.IsIn(text));
    }

    [Theory]
    [InlineData("Madchenname")]
    [InlineData("Kleinmadchen")]
    [InlineData("madchen")]
    [InlineData("Das Mädchen")]
    [InlineData("")]
    public void IsIn_IgnoresOtherWordsAndOtherCase(string text)
    {
        Assert.False(_suggestion.IsIn(text));
    }

    [Theory]
    [InlineData("Das Madchen lief.", 4)]
    [InlineData("Madchenname, Madchen", 13)]
    [InlineData("Das Mädchen", -1)]
    public void FindIn_ReturnsWhereTheWholeWordFirstOccurs(string text, int expected)
    {
        Assert.Equal(expected, _suggestion.FindIn(text));
    }

    [Fact]
    public void ApplyTo_ReplacesEveryWholeWordAndKeepsThePunctuation()
    {
        var text = "„Madchen“, rief sie. Das Madchen-Haus\nund der Madchenname.";

        Assert.Equal("„Mädchen“, rief sie. Das Mädchen-Haus\nund der Madchenname.", _suggestion.ApplyTo(text));
    }

    [Fact]
    public void ApplyTo_TreatsSpecialCharactersLiterally()
    {
        var suggestion = new WordSuggestion("a.b", "$1");

        Assert.Equal("x $1 axb", suggestion.ApplyTo("x a.b axb"));
    }
}
