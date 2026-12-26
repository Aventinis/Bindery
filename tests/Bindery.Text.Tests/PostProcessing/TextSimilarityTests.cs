using Bindery.Text.PostProcessing;

namespace Bindery.Text.Tests.PostProcessing;

public sealed class TextSimilarityTests
{
    [Theory]
    [InlineData("THE SILVER LAKE", "thesilverlake")]
    [InlineData("T H E  S I L V E R", "thesilver")]
    [InlineData("24 THE SILVER LAKE", "thesilverlake")]
    [InlineData("THE SILVER LAKE I25", "thesilverlake")]
    [InlineData("Über den Fluss", "überdenfluss")]
    [InlineData("12", "")]
    public void Key_KeepsTheLettersWithoutAPageNumberAtEitherEnd(string text, string expected)
    {
        Assert.Equal(expected, TextSimilarity.Key(text));
    }

    [Fact]
    public void Ratio_IsOneForEqualKeys()
    {
        Assert.Equal(1, TextSimilarity.Ratio("thesilverlake", "thesilverlake"));
    }

    [Fact]
    public void Ratio_ToleratesSingleLetterErrors()
    {
        Assert.True(TextSimilarity.Ratio("thesilverlake", "thesilvcrlakc") >= 0.8);
    }

    [Fact]
    public void Ratio_IsLowForDifferentLines()
    {
        Assert.True(TextSimilarity.Ratio("chapterten", "chaptereleven") < 0.8);
        Assert.True(TextSimilarity.Ratio("thesilverlake", "anightinthewoods") < 0.5);
    }

    [Fact]
    public void Ratio_IsOneForTwoEmptyKeys()
    {
        Assert.Equal(1, TextSimilarity.Ratio(string.Empty, string.Empty));
    }
}
