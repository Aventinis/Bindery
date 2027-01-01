using Bindery.Text.Typography;

namespace Bindery.Text.Tests.Typography;

public sealed class DashesTests
{
    [Theory]
    [InlineData("Anna came - late as always - and sat down.", "Anna came – late as always – and sat down.")]
    [InlineData("Ben waited at the door -", "Ben waited at the door –")]
    [InlineData("'You could be -?' asked Clara.", "'You could be –?' asked Clara.")]
    [InlineData("'Not the -' Ben stopped.", "'Not the –' Ben stopped.")]
    [InlineData("»Ich wollte -«, sagte der Bäcker.", "»Ich wollte –«, sagte der Bäcker.")]
    [InlineData("the red door - , then left", "the red door – , then left")]
    [InlineData("a - b", "a – b")]
    public void Typeset_TurnsHyphensBetweenSpacesIntoDashes(string text, string expected)
    {
        Assert.Equal(expected, Dashes.Typeset(text));
    }

    [Theory]
    [InlineData("a well-known baker")]
    [InlineData("die Nord- und Südhalle")]
    [InlineData("the -ing form")]
    [InlineData("- a list item")]
    [InlineData("page 5 - 3 more")]
    [InlineData("then -- after a pause")]
    [InlineData("-")]
    [InlineData("")]
    public void Typeset_LeavesOtherHyphens(string text)
    {
        Assert.Equal(text, Dashes.Typeset(text));
    }

    [Fact]
    public void Typeset_KeepsTheLength()
    {
        const string text = "Anna - Ben - Clara -";

        Assert.Equal(text.Length, Dashes.Typeset(text).Length);
    }

    [Fact]
    public void Typeset_ReturnsTheSameTextWithoutDashes()
    {
        const string text = "No dashes in this sentence.";

        Assert.Same(text, Dashes.Typeset(text));
    }
}
