using Bindery.Text.Contents;

namespace Bindery.Text.Tests.Contents;

public sealed class ContentsTitleTests
{
    [Theory]
    [InlineData("The Silver Lake", "The Silver Lake", true)]
    [InlineData("THE SILVER LAKE", "The Silvcr Lake", true)]
    [InlineData("3. The Silver Lake", "The Silver Lake", true)]
    [InlineData("Ice", "Ice", true)]
    [InlineData("Ice", "Ica", false)]
    [InlineData("The Silver Lake", "The Storm", false)]
    [InlineData("The Storm came at night", "The Storm", false)]
    public void IsSame_ComparesTheLetters(string text, string title, bool same)
    {
        Assert.Equal(same, ContentsTitle.IsSame(text, title));
    }

    [Theory]
    [InlineData("Chapter Three – The Silver Lake", "The Silver Lake", true)]
    [InlineData("The Silver Lake", "Chapter Three: The Silver Lake", true)]
    [InlineData("The Silver Lake – A Journey", "The Silver Lake", true)]
    [InlineData("Chapter Three – The Storm", "The Silver Lake", false)]
    [InlineData("Chapter Three – Ice", "Ice", false)]
    public void Matches_AcceptsAHeadingThatBeginsOrEndsWithTheTitle(string heading, string title, bool matches)
    {
        Assert.Equal(matches, ContentsTitle.Matches(heading, title));
    }
}
