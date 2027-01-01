namespace Bindery.Text.Typography;

/// <summary>Where a straight quotation mark stands against the words around it.</summary>
internal enum MarkPlace
{
    /// <summary>Neither clearly before nor after a word: on its own, between a word and a space, …</summary>
    Unclear,

    /// <summary>Between two letters: an apostrophe (<c>don't</c>, <c>geht's</c>).</summary>
    BetweenLetters,

    /// <summary>At the start of a number: an elided century (<c>'90s</c>).</summary>
    BeforeDigit,

    /// <summary>At the start of a word: an opening mark or an elision (<c>'em</c>).</summary>
    BeforeWord,

    /// <summary>At the end of a word or after punctuation: a closing mark or a possessive (<c>the Joneses'</c>).</summary>
    AfterWord,
}
