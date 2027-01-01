using Bindery.Text.Typography;

namespace Bindery.Text.Tests.Typography;

public sealed class TypographyRulesTests
{
    [Theory]
    [InlineData("don't", 3, nameof(MarkPlace.BetweenLetters))]
    [InlineData("the '90s", 4, nameof(MarkPlace.BeforeDigit))]
    [InlineData("say 'hi", 4, nameof(MarkPlace.BeforeWord))]
    [InlineData("'hi", 0, nameof(MarkPlace.BeforeWord))]
    [InlineData("(\"hi", 1, nameof(MarkPlace.BeforeWord))]
    [InlineData("\"'Tis", 1, nameof(MarkPlace.BeforeWord))]
    [InlineData("hi' there", 2, nameof(MarkPlace.AfterWord))]
    [InlineData("hi,' she", 3, nameof(MarkPlace.AfterWord))]
    [InlineData("hi?'\"", 4, nameof(MarkPlace.AfterWord))]
    [InlineData("I –' she", 3, nameof(MarkPlace.AfterWord))]
    [InlineData("I -' she", 3, nameof(MarkPlace.Unclear))]
    [InlineData("– 'Tis", 2, nameof(MarkPlace.BeforeWord))]
    [InlineData("a ' b", 2, nameof(MarkPlace.Unclear))]
    [InlineData("'", 0, nameof(MarkPlace.Unclear))]
    public void MarkPlaces_Of(string text, int index, string expected)
    {
        Assert.Equal(Enum.Parse<MarkPlace>(expected), MarkPlaces.Of(text, index));
    }

    [Theory]
    [InlineData('\'', null, nameof(TypographicConvention.English))]
    [InlineData('"', "de", nameof(TypographicConvention.English))]
    [InlineData('“', null, nameof(TypographicConvention.English))]
    [InlineData('»', "en", nameof(TypographicConvention.GermanGuillemets))]
    [InlineData('›', null, nameof(TypographicConvention.GermanGuillemets))]
    [InlineData('„', null, nameof(TypographicConvention.GermanLow))]
    [InlineData(null, "en", nameof(TypographicConvention.English))]
    [InlineData(null, "EN-gb", nameof(TypographicConvention.English))]
    [InlineData(null, "de-AT", nameof(TypographicConvention.GermanGuillemets))]
    [InlineData(null, "de_CH", nameof(TypographicConvention.GermanGuillemets))]
    [InlineData(null, "fr", nameof(TypographicConvention.Neutral))]
    [InlineData(null, "und", nameof(TypographicConvention.Neutral))]
    [InlineData(null, null, nameof(TypographicConvention.Neutral))]
    public void TypographicConventions_StyleFirstThenLanguage(char? style, string? language, string expected)
    {
        Assert.Equal(Enum.Parse<TypographicConvention>(expected), TypographicConventions.For(style, language));
    }

    [Theory]
    [InlineData("'em all", nameof(TypographicConvention.English), true)]
    [InlineData("'Tis", nameof(TypographicConvention.English), true)]
    [InlineData("'n' roll", nameof(TypographicConvention.English), true)]
    [InlineData("'s geht", nameof(TypographicConvention.GermanGuillemets), true)]
    [InlineData("'rüber", nameof(TypographicConvention.GermanLow), true)]
    [InlineData("'s geht", nameof(TypographicConvention.English), false)]
    [InlineData("'em", nameof(TypographicConvention.GermanGuillemets), false)]
    [InlineData("'emma", nameof(TypographicConvention.English), false)]
    [InlineData("'em", nameof(TypographicConvention.Neutral), false)]
    [InlineData("'", nameof(TypographicConvention.English), false)]
    public void Elisions_IsAt(string text, string convention, bool expected)
    {
        Assert.Equal(expected, Elisions.IsAt(text, 1, Enum.Parse<TypographicConvention>(convention)));
    }
}
