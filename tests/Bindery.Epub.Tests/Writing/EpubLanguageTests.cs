using Bindery.Epub.Writing;

namespace Bindery.Epub.Tests.Writing;

public sealed class EpubLanguageTests
{
    [Theory]
    [InlineData("de", "de")]
    [InlineData(" en ", "en")]
    [InlineData("pt-BR", "pt-BR")]
    [InlineData("zh-Hant-TW", "zh-Hant-TW")]
    [InlineData(null, "und")]
    [InlineData("", "und")]
    [InlineData("de_DE", "und")]
    [InlineData("German", "und")]
    public void Resolve_KeepsAValidTagAndFallsBackToUndetermined(string? language, string expected)
    {
        Assert.Equal(expected, EpubLanguage.Resolve(language));
    }
}
