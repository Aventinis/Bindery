using Bindery.Core.Text;

namespace Bindery.Core.Tests.Text;

public sealed class WordTextTests
{
    [Theory]
    [InlineData("„Anna,", "Anna")]
    [InlineData("(sagte)", "sagte")]
    [InlineData("Wort-", "Wort")]
    [InlineData("Nord-Süd", "Nord-Süd")]
    [InlineData(" er. ", "er")]
    [InlineData("–", "")]
    public void Core_RemovesThePunctuationAround(string word, string expected)
    {
        Assert.Equal(expected, WordText.Core(word));
    }

    [Theory]
    [InlineData("Anna lief", "Anna", 0)]
    [InlineData("Annas Anna", "Anna", 6)]
    [InlineData("„Anna!“", "Anna", 1)]
    [InlineData("Johanna", "Anna", -1)]
    [InlineData("anna", "Anna", -1)]
    public void IndexOfWhole_FindsOnlyWholeWords(string text, string word, int expected)
    {
        Assert.Equal(expected, WordText.IndexOfWhole(text, word));
    }

    [Fact]
    public void ReplaceWhole_ReplacesEveryWholeWord()
    {
        Assert.Equal("Eva, Annas Eva-Haus", WordText.ReplaceWhole("Anna, Annas Anna-Haus", "Anna", "Eva"));
    }

    [Fact]
    public void IndexOfWhole_RejectsAnEmptyWord()
    {
        Assert.Throws<ArgumentException>(() => WordText.IndexOfWhole("text", string.Empty));
    }
}
