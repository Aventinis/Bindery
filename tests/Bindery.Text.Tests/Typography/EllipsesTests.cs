using Bindery.Text.Typography;

namespace Bindery.Text.Tests.Typography;

public sealed class EllipsesTests
{
    [Theory]
    [InlineData("Well... maybe.", "Well… maybe.")]
    [InlineData("And then ...", "And then …")]
    [InlineData("...and so it began.", "…and so it began.")]
    [InlineData("She was gone....", "She was gone….")]
    [InlineData("'Wait...' said Anna. 'Ben...?'", "'Wait…' said Anna. 'Ben…?'")]
    public void Typeset_TurnsThreeDotsIntoAnEllipsis(string text, string expected)
    {
        Assert.Equal(expected, Ellipses.Typeset(text));
    }

    [Theory]
    [InlineData("Two dots.. stay")]
    [InlineData("Chapter one ..... 7")]
    [InlineData("A single full stop.")]
    [InlineData("")]
    public void Typeset_LeavesOtherDots(string text)
    {
        Assert.Equal(text, Ellipses.Typeset(text));
    }

    [Fact]
    public void Typeset_ShortensTheTextByTwoForEachEllipsis()
    {
        const string text = "One... two... three.";

        Assert.Equal(text.Length - 4, Ellipses.Typeset(text).Length);
    }

    [Fact]
    public void Typeset_ReturnsTheSameTextWithoutEllipses()
    {
        const string text = "No ellipsis here.";

        Assert.Same(text, Ellipses.Typeset(text));
    }
}
