using Bindery.Text.PostProcessing;

namespace Bindery.Text.Tests.PostProcessing;

public sealed class QuotationMarksTests
{
    [Theory]
    [InlineData("'Come in", 0)]
    [InlineData("He said \"yes", 8)]
    [InlineData("‘Come in", 0)]
    [InlineData("»Komm", 0)]
    [InlineData("„Komm", 0)]
    [InlineData("(‚Komm", 1)]
    public void IsOpeningAt_AMarkBeforeAWord(string text, int index)
    {
        Assert.True(QuotationMarks.IsOpeningAt(text, index));
    }

    [Theory]
    [InlineData("don't", 3)]
    [InlineData("Anna's", 4)]
    [InlineData("yes,' said", 4)]
    [InlineData("' alone", 0)]
    public void IsOpeningAt_NotAnApostropheOrAClosingMark(string text, int index)
    {
        Assert.False(QuotationMarks.IsOpeningAt(text, index));
    }

    [Theory]
    [InlineData("in,' said", 3)]
    [InlineData("here?\" asked", 5)]
    [InlineData("now!’ she", 4)]
    [InlineData("komm,« sagte", 5)]
    [InlineData("komm!“ rief", 5)]
    public void IsSpeechEndAt_AClosingMarkAfterCommaQuestionOrExclamationMark(string text, int index)
    {
        Assert.True(QuotationMarks.IsSpeechEndAt(text, index));
    }

    [Theory]
    [InlineData("the Joneses' dog", 11)]
    [InlineData("the end.' Then", 7)]
    [InlineData("don't", 3)]
    public void IsSpeechEndAt_NotAPossessiveASentenceEndOrAnApostrophe(string text, int index)
    {
        Assert.False(QuotationMarks.IsSpeechEndAt(text, index));
    }

    [Fact]
    public void IsClosingAt_APluralPossessiveClosesButNotSurely()
    {
        const string text = "the Joneses' dog";

        Assert.True(QuotationMarks.IsClosingAt(text, 11));
        Assert.False(QuotationMarks.SurelyClosesAt(text, 11));
    }

    [Theory]
    [InlineData('\'', '\'')]
    [InlineData('"', '"')]
    [InlineData('’', '‘')]
    [InlineData('”', '“')]
    [InlineData('«', '»')]
    [InlineData('“', '„')]
    [InlineData('‹', '›')]
    [InlineData('‘', '‚')]
    public void OpeningFor_ThePairOfEachConvention(char closing, char opening)
    {
        Assert.Equal(opening, QuotationMarks.OpeningFor(closing));
    }

    [Fact]
    public void OpeningFor_ThrowsForACharacterThatClosesNothing()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => QuotationMarks.OpeningFor('x'));
    }

    [Theory]
    [InlineData('\'', '\'')]
    [InlineData('"', '"')]
    [InlineData('‘', '’')]
    [InlineData('“', '”')]
    [InlineData('»', '«')]
    [InlineData('„', '“')]
    [InlineData('›', '‹')]
    [InlineData('‚', '‘')]
    public void ClosingFor_ThePairOfEachConvention(char opening, char closing)
    {
        Assert.Equal(closing, QuotationMarks.ClosingFor(opening));
    }

    [Fact]
    public void ClosingFor_ThrowsForACharacterThatOpensNothing()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => QuotationMarks.ClosingFor('«'));
    }

    [Theory]
    [InlineData("»Ich bin gleich zurück.", true)]
    [InlineData("»Ja«, sagte er.", false)]
    [InlineData("He went to the Joneses'", false)]
    [InlineData("'He came to the Joneses' house.", true)]
    [InlineData("No quotation at all.", false)]
    public void EndsOpen_WhetherAQuotationIsStillOpen(string text, bool expected)
    {
        Assert.Equal(expected, QuotationMarks.EndsOpen(text));
    }
}
