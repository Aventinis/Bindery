using System.Collections.Frozen;

namespace Bindery.Text.PostProcessing;

/// <summary>
/// The words a speech tag is made of, in German and English (#87): verbs that introduce spoken words, and the subjects
/// that may follow or precede them. The lists are short and curated – a verb that often means something else (German
/// <c>fuhr</c>, English <c>told</c>) or reports thoughts rather than speech (<c>dachte</c>, <c>thought</c>) is left out.
/// </summary>
internal static class SpeechTagWords
{
    /// <summary>German verbs of speech, past and present tense.</summary>
    public static readonly FrozenSet<string> GermanVerbs = Words(
        "sagte", "sagt", "fragte", "fragt", "rief", "ruft", "antwortete", "antwortet", "erwiderte", "erwidert",
        "entgegnete", "entgegnet", "flüsterte", "flüstert", "murmelte", "murmelt", "meinte", "meint", "schrie", "schreit",
        "brüllte", "brüllt", "erklärte", "erklärt", "bemerkte", "bemerkt", "wiederholte", "wiederholt", "seufzte",
        "seufzt", "knurrte", "knurrt", "stöhnte", "stöhnt");

    /// <summary>English verbs of speech.</summary>
    public static readonly FrozenSet<string> EnglishVerbs = Words(
        "said", "says", "asked", "asks", "replied", "replies", "answered", "cried", "shouted", "called", "whispered",
        "muttered", "murmured", "added", "exclaimed", "repeated", "snapped", "demanded", "insisted", "suggested",
        "remarked", "agreed", "protested", "explained");

    /// <summary>German pronouns that stand for the speaker.</summary>
    public static readonly FrozenSet<string> GermanPronouns = Words("er", "sie", "es", "ich", "wir", "ihr", "du", "man");

    /// <summary>German articles and possessives that start a speaker such as <c>der Bäcker</c> or <c>seine Mutter</c>.</summary>
    public static readonly FrozenSet<string> GermanDeterminers = Words(
        "der", "die", "das", "den", "dem", "des", "ein", "eine", "einer", "einem", "sein", "seine", "ihr", "ihre", "mein",
        "meine");

    /// <summary>English pronouns that stand for the speaker.</summary>
    public static readonly FrozenSet<string> EnglishPronouns = Words("he", "she", "i", "they", "we", "you", "it");

    /// <summary>English articles, possessives and titles that start a speaker such as <c>the man</c>.</summary>
    public static readonly FrozenSet<string> EnglishDeterminers = Words(
        "the", "a", "his", "her", "their", "my", "mr", "mrs", "miss");

    /// <summary>Words that start reported speech after a tag (<c>fragte er, ob …</c>) rather than a quotation.</summary>
    public static readonly FrozenSet<string> IndirectSpeech = Words(
        "ob", "dass", "wie", "was", "warum", "wo", "wer", "wann", "whether", "that", "if", "how", "what", "why", "where",
        "who");

    /// <summary>A set of words compared without regard to case.</summary>
    private static FrozenSet<string> Words(params string[] words)
    {
        return words.ToFrozenSet(StringComparer.OrdinalIgnoreCase);
    }
}
