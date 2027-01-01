using Bindery.Text.Typography;

namespace Bindery.Text.Tests.Typography;

public sealed class StraightMarksTests
{
    [Theory]
    [InlineData("'Come in,' said Anna.", "‘Come in,’ said Anna.")]
    [InlineData("\"Come in,\" said Anna.", "“Come in,” said Anna.")]
    [InlineData("Don't go, it's late.", "Don’t go, it’s late.")]
    [InlineData("the Joneses' dog", "the Joneses’ dog")]
    [InlineData("back in the '90s", "back in the ’90s")]
    [InlineData("rock 'n' roll", "rock ’n’ roll")]
    [InlineData("Tell 'em to wait.", "Tell ’em to wait.")]
    [InlineData("'Tis late.", "’Tis late.")]
    [InlineData("'Where?' 'Here.'", "‘Where?’ ‘Here.’")]
    [InlineData("\"She said 'no,' and left.\"", "“She said ‘no,’ and left.”")]
    [InlineData("'and then we left,' she said.", "‘and then we left,’ she said.")]
    [InlineData("'It was late. We went home.", "‘It was late. We went home.")]
    [InlineData("(\"Yes\")", "(“Yes”)")]
    public void Typeset_English(string text, string expected)
    {
        Assert.Equal(expected, StraightMarks.Typeset(text, TypographicConvention.English));
    }

    [Theory]
    [InlineData("and 'lol is what he wrote")]
    [InlineData("a ' b")]
    [InlineData("5 \" 6")]
    public void Typeset_EnglishLeavesUnclearMarksStraight(string text)
    {
        Assert.Equal(text, StraightMarks.Typeset(text, TypographicConvention.English));
    }

    [Theory]
    [InlineData("»Wie geht's?«, fragte Zeus'.", "»Wie geht’s?«, fragte Zeus’.")]
    [InlineData("Ich hab 's gesehen.", "Ich hab ’s gesehen.")]
    [InlineData("Komm 'rein!", "Komm ’rein!")]
    [InlineData("Er las \"Faust\" und 'Werther'.", "Er las \"Faust\" und 'Werther’.")]
    public void Typeset_GermanGuillemetsSetsOnlyApostrophes(string text, string expected)
    {
        Assert.Equal(expected, StraightMarks.Typeset(text, TypographicConvention.GermanGuillemets));
    }

    [Theory]
    [InlineData("\"Komm her\", sagte er.", "„Komm her“, sagte er.")]
    [InlineData("Wie geht's?", "Wie geht’s?")]
    [InlineData("Er sagte 'nein'.", "Er sagte 'nein'.")]
    [InlineData("Ich hab 's gesehen.", "Ich hab ’s gesehen.")]
    public void Typeset_GermanLow(string text, string expected)
    {
        Assert.Equal(expected, StraightMarks.Typeset(text, TypographicConvention.GermanLow));
    }

    [Theory]
    [InlineData("Don't 'Go' \"now\".", "Don’t 'Go' \"now\".")]
    [InlineData("the '90s", "the ’90s")]
    [InlineData("rock 'n' roll", "rock 'n' roll")]
    public void Typeset_NeutralSetsOnlySureApostrophes(string text, string expected)
    {
        Assert.Equal(expected, StraightMarks.Typeset(text, TypographicConvention.Neutral));
    }

    [Theory]
    [InlineData("")]
    [InlineData("No marks at all.")]
    [InlineData("»Schon typografisch«, ‘really’.")]
    public void Typeset_KeepsTextWithoutStraightMarks(string text)
    {
        Assert.Same(text, StraightMarks.Typeset(text, TypographicConvention.English));
    }

    [Theory]
    [InlineData("'Come in,' said Anna. \"Don't!\" 'em '90s")]
    [InlineData("\"'\"'")]
    public void Typeset_KeepsTheLength(string text)
    {
        Assert.Equal(text.Length, StraightMarks.Typeset(text, TypographicConvention.English).Length);
    }
}
