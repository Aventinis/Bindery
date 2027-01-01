namespace Bindery.Text.PostProcessing;

/// <summary>
/// A speech tag after spoken words (#87): the punctuation that ends them – <c>,</c> <c>?</c> <c>!</c>, also <c>?,</c> –
/// followed by a verb of speech and its speaker (<c>, sagte er</c>, <c>, sagte der Bäcker</c>, <c>? asked Anna</c>) or,
/// in English, by the speaker and the verb (<c>, she said</c>). The words come from <see cref="SpeechTagWords"/>; a
/// capitalized verb starts a sentence and is no tag.
/// </summary>
/// <param name="Punctuation">The index of the first punctuation mark.</param>
/// <param name="Comma">The index of the comma among the punctuation, or -1 without one.</param>
/// <param name="End">The index right after the tag's last word.</param>
internal readonly record struct SpeechTag(int Punctuation, int Comma, int End)
{
    private const string SpeechEnd = ",?!";

    private const string PunctuationBefore = "?!.…";

    /// <summary>The speech tag whose punctuation starts at <paramref name="index"/>, if there is one.</summary>
    public static SpeechTag? At(string text, int index)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (!EndsSpeechAt(text, index))
        {
            return null;
        }

        var comma = CommaAt(text, index);
        var afterPunctuation = Math.Max(index, comma) + 1;

        if (afterPunctuation >= text.Length || text[afterPunctuation] != ' ')
        {
            return null;
        }

        return TagEnd(text, afterPunctuation + 1) is { } end
            ? new SpeechTag(index, comma, end)
            : null;
    }

    private static bool EndsSpeechAt(string text, int index)
    {
        if (index <= 0 || !SpeechEnd.Contains(text[index], StringComparison.Ordinal))
        {
            return false;
        }

        var before = text[index - 1];

        return char.IsLetterOrDigit(before) || PunctuationBefore.Contains(before, StringComparison.Ordinal);
    }

    private static int CommaAt(string text, int index)
    {
        if (text[index] == ',')
        {
            return index;
        }

        return index + 1 < text.Length && text[index + 1] == ',' ? index + 1 : -1;
    }

    /// <summary>The end of the verb and speaker that start at <paramref name="start"/>, if they form a tag.</summary>
    private static int? TagEnd(string text, int start)
    {
        if (WordAt(text, start) is not { } first || NextWord(text, first) is not { } second)
        {
            return null;
        }

        var firstWord = text[first.Start..first.End];

        if (char.IsUpper(firstWord[0]) && IsVerb(firstWord))
        {
            return null;
        }

        if (SpeechTagWords.GermanVerbs.Contains(firstWord))
        {
            return SpeakerEnd(text, second, SpeechTagWords.GermanPronouns, SpeechTagWords.GermanDeterminers, nounCapitalized: true);
        }

        if (SpeechTagWords.EnglishVerbs.Contains(firstWord))
        {
            return SpeakerEnd(text, second, SpeechTagWords.EnglishPronouns, SpeechTagWords.EnglishDeterminers, nounCapitalized: false);
        }

        var secondWord = text[second.Start..second.End];

        return SpeechTagWords.EnglishVerbs.Contains(secondWord) && IsEnglishSpeaker(firstWord) ? second.End : null;
    }

    /// <summary>
    /// The end of the speaker at <paramref name="word"/>: an article or possessive with the noun right after it, a
    /// pronoun, or a name.
    /// </summary>
    private static int? SpeakerEnd(
        string text,
        (int Start, int End) word,
        IReadOnlySet<string> pronouns,
        IReadOnlySet<string> determiners,
        bool nounCapitalized)
    {
        var value = text[word.Start..word.End];

        if (determiners.Contains(value) && NextWord(text, word) is { } noun && (!nounCapitalized || char.IsUpper(text[noun.Start])))
        {
            return noun.End;
        }

        if (pronouns.Contains(value) || (char.IsUpper(value[0]) && !determiners.Contains(value)))
        {
            return word.End;
        }

        return null;
    }

    private static bool IsEnglishSpeaker(string word)
    {
        return SpeechTagWords.EnglishPronouns.Contains(word)
            || (char.IsUpper(word[0]) && !SpeechTagWords.EnglishDeterminers.Contains(word));
    }

    private static bool IsVerb(string word)
    {
        return SpeechTagWords.GermanVerbs.Contains(word) || SpeechTagWords.EnglishVerbs.Contains(word);
    }

    /// <summary>The word after <paramref name="word"/>, separated by exactly one space.</summary>
    private static (int Start, int End)? NextWord(string text, (int Start, int End) word)
    {
        return word.End < text.Length && text[word.End] == ' ' ? WordAt(text, word.End + 1) : null;
    }

    /// <summary>
    /// The word that starts at <paramref name="start"/>: letters, with an apostrophe between letters
    /// (<c>O'Neill</c>).
    /// </summary>
    private static (int Start, int End)? WordAt(string text, int start)
    {
        var end = start;

        while (end < text.Length && (char.IsLetter(text[end]) || IsInnerApostrophe(text, end, start)))
        {
            end++;
        }

        return end > start ? (start, end) : null;
    }

    private static bool IsInnerApostrophe(string text, int index, int start)
    {
        return text[index] is '\'' or '’'
            && index > start
            && index + 1 < text.Length
            && char.IsLetter(text[index + 1]);
    }
}
