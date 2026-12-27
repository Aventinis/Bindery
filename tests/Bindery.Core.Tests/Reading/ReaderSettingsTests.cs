using Bindery.Core.Reading;

namespace Bindery.Core.Tests.Reading;

public sealed class ReaderSettingsTests
{
    [Fact]
    public void Default_IsMediumSerifTextOnDayPaper()
    {
        var settings = ReaderSettings.Default;

        Assert.Equal(ReaderSettings.DefaultFontSize, settings.FontSize);
        Assert.Equal(ReaderFont.Serif, settings.Font);
        Assert.Equal(ReaderLineSpacing.Normal, settings.LineSpacing);
        Assert.Equal(ReaderMargins.Normal, settings.Margins);
        Assert.Equal(ReaderTheme.Day, settings.Theme);
    }

    [Fact]
    public void Larger_GrowsByOneStep()
    {
        Assert.Equal(ReaderSettings.DefaultFontSize + ReaderSettings.FontSizeStep, ReaderSettings.Default.Larger().FontSize);
    }

    [Fact]
    public void Smaller_ShrinksByOneStep()
    {
        Assert.Equal(ReaderSettings.DefaultFontSize - ReaderSettings.FontSizeStep, ReaderSettings.Default.Smaller().FontSize);
    }

    [Fact]
    public void Larger_StopsAtTheLargestSize()
    {
        var settings = ReaderSettings.Default with { FontSize = ReaderSettings.MaxFontSize };

        Assert.False(settings.CanGrow);
        Assert.Equal(ReaderSettings.MaxFontSize, settings.Larger().FontSize);
    }

    [Fact]
    public void Smaller_StopsAtTheSmallestSize()
    {
        var settings = ReaderSettings.Default with { FontSize = ReaderSettings.MinFontSize };

        Assert.False(settings.CanShrink);
        Assert.Equal(ReaderSettings.MinFontSize, settings.Smaller().FontSize);
    }

    [Fact]
    public void Larger_KeepsTheOtherSettings()
    {
        var settings = new ReaderSettings(20, ReaderFont.Sans, ReaderLineSpacing.Relaxed, ReaderMargins.Wide, ReaderTheme.Night);

        Assert.Equal(settings with { FontSize = 22 }, settings.Larger());
    }

    [Theory]
    [InlineData(0, ReaderSettings.MinFontSize)]
    [InlineData(13, ReaderSettings.MinFontSize)]
    [InlineData(17, 17)]
    [InlineData(31, ReaderSettings.MaxFontSize)]
    [InlineData(int.MaxValue, ReaderSettings.MaxFontSize)]
    public void ClampFontSize_KeepsTheSizeInRange(int fontSize, int expected)
    {
        Assert.Equal(expected, ReaderSettings.ClampFontSize(fontSize));
    }
}
