using Bindery.Text.Contents;

namespace Bindery.Text.Tests.Contents;

public sealed class PrintedNumberTests
{
    [Theory]
    [InlineData("7", 7)]
    [InlineData("217", 217)]
    [InlineData("l7", 17)]
    [InlineData("I09", 109)]
    [InlineData("1O", 10)]
    [InlineData("|2", 12)]
    [InlineData("– 12 –", 12)]
    [InlineData(" 45. ", 45)]
    public void TryParse_ReadsArabicNumbersAsTheEngineRecognizesThem(string text, int expected)
    {
        Assert.True(PrintedNumber.TryParse(text, out var number));
        Assert.Equal(expected, number);
    }

    [Theory]
    [InlineData("")]
    [InlineData("xii")]
    [InlineData("lI")]
    [InlineData("12a")]
    [InlineData("12345")]
    [InlineData("0")]
    public void TryParse_RejectsOtherText(string text)
    {
        Assert.False(PrintedNumber.TryParse(text, out _));
    }
}
