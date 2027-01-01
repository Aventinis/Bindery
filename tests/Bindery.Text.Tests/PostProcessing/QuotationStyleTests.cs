using Bindery.Text.PostProcessing;

namespace Bindery.Text.Tests.PostProcessing;

public sealed class QuotationStyleTests
{
    [Fact]
    public void Of_TheMarkThatPrevails()
    {
        var texts = Enumerable.Repeat("»Ja«, sagte er.", 3).Append("He said 'yes.'");

        Assert.Equal('»', QuotationStyle.Of(texts));
    }

    [Fact]
    public void Of_CountsClosingMarksForTheirOpeningMark()
    {
        var texts = Enumerable.Repeat("Yes,' he said.", 6).Append("\"Yes,\" she said.");

        Assert.Equal('\'', QuotationStyle.Of(texts));
    }

    [Fact]
    public void Of_LeavesPossessivesOut()
    {
        var texts = Enumerable.Repeat("the Joneses' dog", 6).Append("»Ja«, sagte er. »Nein«, sagte sie.");

        Assert.Null(QuotationStyle.Of(texts));
    }

    [Fact]
    public void Of_UnknownWithTooFewMarks()
    {
        Assert.Null(QuotationStyle.Of(["»Ja«, sagte er.", "»Nein, sagte sie."]));
    }

    [Fact]
    public void Of_UnknownWhenNoMarkPrevails()
    {
        var texts = Enumerable.Repeat("»Ja«, sagte er.", 3).Concat(Enumerable.Repeat("'Yes,' he said.", 2));

        Assert.Null(QuotationStyle.Of(texts));
    }

    [Fact]
    public void Of_UnknownWithoutMarks()
    {
        Assert.Null(QuotationStyle.Of(["He came home.", "It's late."]));
    }

    [Theory]
    [InlineData('»')]
    [InlineData('„')]
    [InlineData('›')]
    [InlineData('‚')]
    public void ClosingPosition_GermanClosesBeforeTheComma(char opening)
    {
        Assert.Equal(8, QuotationStyle.ClosingPosition(new SpeechTag(7, 8, 20), opening));
        Assert.Equal(8, QuotationStyle.ClosingPosition(new SpeechTag(8, 8, 20), opening));
    }

    [Fact]
    public void ClosingPosition_GermanClosesAfterAQuestionMarkWithoutComma()
    {
        Assert.Equal(8, QuotationStyle.ClosingPosition(new SpeechTag(7, -1, 20), '»'));
    }

    [Theory]
    [InlineData('\'')]
    [InlineData('"')]
    [InlineData('‘')]
    [InlineData('“')]
    public void ClosingPosition_EnglishClosesAfterThePunctuation(char opening)
    {
        Assert.Equal(9, QuotationStyle.ClosingPosition(new SpeechTag(8, 8, 20), opening));
        Assert.Equal(9, QuotationStyle.ClosingPosition(new SpeechTag(8, -1, 20), opening));
    }
}
