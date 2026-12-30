using Bindery.Core.Models;

namespace Bindery.Core.Tests.Models;

public sealed class TextConfidenceTests
{
    [Theory]
    [InlineData(0.0, true)]
    [InlineData(0.69, true)]
    [InlineData(0.7, false)]
    [InlineData(0.95, false)]
    public void IsUncertain_ComparesRecognizedTextWithTheThreshold(double confidence, bool expected)
    {
        Assert.Equal(expected, TextConfidence.IsUncertain(PageTextSource.Ocr, confidence));
    }

    [Theory]
    [InlineData(0.0, true)]
    [InlineData(0.49, true)]
    [InlineData(0.5, false)]
    [InlineData(0.9, false)]
    [InlineData(null, false)]
    public void IsUncertainWord_ComparesTheWordConfidenceWithTheThreshold(double? confidence, bool expected)
    {
        Assert.Equal(expected, TextConfidence.IsUncertainWord(confidence));
    }

    [Fact]
    public void IsUncertain_IsFalseForTextTheUserEdited()
    {
        Assert.False(TextConfidence.IsUncertain(PageTextSource.UserEdited, 0.2));
    }

    [Fact]
    public void IsUncertain_IsFalseWithoutConfidence()
    {
        Assert.False(TextConfidence.IsUncertain(PageTextSource.Ocr, null));
    }

    [Fact]
    public void PageTextAndStatus_UseTheSameRule()
    {
        var text = new PageText(Guid.NewGuid(), "text", PageTextSource.Ocr, 0.5, DateTimeOffset.UnixEpoch);
        var status = new PageTextStatus(text.PageId, text.Source, text.Confidence);

        Assert.True(text.IsUncertain);
        Assert.True(status.IsUncertain);
    }
}
