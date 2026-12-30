using Bindery.Core.Text;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>Records what it was asked and returns <see cref="Result"/>.</summary>
internal sealed class RecordingWordSuggester : IWordSuggester
{
    public IReadOnlyList<PageWords> Pages { get; private set; } = [];

    public IReadOnlyCollection<string> DismissedWords { get; private set; } = [];

    public IReadOnlyList<PageWordSuggestions> Result { get; set; } = [];

    public IReadOnlyList<PageWordSuggestions> Suggest(IReadOnlyList<PageWords> pages, IReadOnlyCollection<string> dismissedWords)
    {
        Pages = pages;
        DismissedWords = dismissedWords;

        return Result;
    }
}
