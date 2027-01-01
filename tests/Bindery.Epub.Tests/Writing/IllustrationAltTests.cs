using Bindery.Epub.Writing;

namespace Bindery.Epub.Tests.Writing;

public sealed class IllustrationAltTests
{
    [Theory]
    [InlineData("de", IllustrationAlt.German)]
    [InlineData("de-AT", IllustrationAlt.German)]
    [InlineData("DE-ch", IllustrationAlt.German)]
    [InlineData("en", IllustrationAlt.Other)]
    [InlineData("en-GB", IllustrationAlt.Other)]
    [InlineData("dea", IllustrationAlt.Other)]
    [InlineData(EpubLanguage.Undetermined, IllustrationAlt.Other)]
    public void For_NamesThePictureInTheBooksLanguage(string language, string expected)
    {
        Assert.Equal(expected, IllustrationAlt.For(language));
    }
}
