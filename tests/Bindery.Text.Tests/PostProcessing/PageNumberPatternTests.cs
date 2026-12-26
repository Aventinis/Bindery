using Bindery.Text.PostProcessing;

namespace Bindery.Text.Tests.PostProcessing;

public sealed class PageNumberPatternTests
{
    [Theory]
    [InlineData("7")]
    [InlineData("170")]
    [InlineData("1024")]
    [InlineData("I2")]
    [InlineData("I09")]
    [InlineData("1O")]
    [InlineData("l7")]
    [InlineData("– 12 –")]
    [InlineData("- 12 -")]
    [InlineData("·12·")]
    [InlineData(" 45 ")]
    [InlineData("i")]
    [InlineData("iv")]
    [InlineData("xiv")]
    [InlineData("xxxix")]
    public void IsPageNumber_AcceptsPageNumbers(string text)
    {
        Assert.True(PageNumberPattern.IsPageNumber(text));
    }

    [Theory]
    [InlineData("")]
    [InlineData("I")]
    [InlineData("l")]
    [InlineData("IO")]
    [InlineData("12345")]
    [InlineData("did")]
    [InlineData("mix")]
    [InlineData("vivid")]
    [InlineData("IV")]
    [InlineData("12 men")]
    [InlineData("Chapter 3")]
    [InlineData("1.5")]
    public void IsPageNumber_RejectsOtherText(string text)
    {
        Assert.False(PageNumberPattern.IsPageNumber(text));
    }
}
