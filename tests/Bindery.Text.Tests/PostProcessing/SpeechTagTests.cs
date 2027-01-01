using Bindery.Text.PostProcessing;

namespace Bindery.Text.Tests.PostProcessing;

public sealed class SpeechTagTests
{
    [Theory]
    [InlineData("Komm her, sagte er.", "sagte er")]
    [InlineData("Komm her, sagte Anna.", "sagte Anna")]
    [InlineData("Komm her, sagte der Bäcker.", "sagte der Bäcker")]
    [InlineData("Komm her, rief seine Mutter.", "rief seine Mutter")]
    [InlineData("Komm her, flüsterte sie leise.", "flüsterte sie")]
    [InlineData("Come here, said Anna.", "said Anna")]
    [InlineData("Come here, asked the man.", "asked the man")]
    [InlineData("Come here, she said.", "she said")]
    [InlineData("Come here, Anna said.", "Anna said")]
    [InlineData("Come here, said O'Neill.", "said O'Neill")]
    public void At_FindsTheVerbAndTheSpeaker(string text, string expected)
    {
        var comma = text.IndexOf(',', StringComparison.Ordinal);

        var tag = SpeechTag.At(text, comma);

        Assert.NotNull(tag);
        Assert.Equal(comma, tag.Value.Punctuation);
        Assert.Equal(comma, tag.Value.Comma);
        Assert.Equal(expected, text[(comma + 2)..tag.Value.End]);
    }

    [Fact]
    public void At_TakesAQuestionMarkWithTheCommaAfterIt()
    {
        const string text = "Kommst du?, fragte er.";

        var tag = SpeechTag.At(text, 9);

        Assert.Equal(new SpeechTag(9, 10, 21), tag);
    }

    [Fact]
    public void At_TakesAQuestionMarkWithoutAComma()
    {
        const string text = "Are you coming? asked Ben.";

        var tag = SpeechTag.At(text, 14);

        Assert.Equal(new SpeechTag(14, -1, 25), tag);
    }

    [Theory]
    [InlineData("Als er kam, ging er nach Hause.")]
    [InlineData("Er kam, Sagte er.")]
    [InlineData("Er kam, sagte.")]
    [InlineData("Er kam, sagte der.")]
    [InlineData("Er kam, sagte der. Sag ich.")]
    [InlineData("Er kam, dachte er.")]
    [InlineData("He came, told her.")]
    [InlineData("He came, the man said.")]
    [InlineData("He came,  said Anna.")]
    [InlineData("He came,said Anna.")]
    public void At_NoTag(string text)
    {
        var comma = text.IndexOf(',', StringComparison.Ordinal);

        Assert.Null(SpeechTag.At(text, comma));
    }

    [Theory]
    [InlineData(", sagte er.", 0)]
    [InlineData("Er kam. sagte er.", 6)]
    public void At_NeedsSpokenWordsBeforeThePunctuation(string text, int index)
    {
        Assert.Null(SpeechTag.At(text, index));
    }

    [Fact]
    public void At_NotAtOtherCharacters()
    {
        Assert.Null(SpeechTag.At("Komm her sagte er.", 4));
    }
}
