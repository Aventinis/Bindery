namespace Bindery.Core.Text;

/// <summary>Why a word of the page under review is marked.</summary>
public enum WordMarkKind
{
    /// <summary>The word was probably misread; a correction is suggested (<see cref="IWordSuggester"/>).</summary>
    Suggestion = 0,

    /// <summary>Text recognition read the word with low confidence (<see cref="Models.TextConfidence.IsUncertainWord"/>).</summary>
    Uncertain = 1,
}
