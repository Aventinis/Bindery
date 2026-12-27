using Bindery.Core.Text;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>Returns fixed suggestions and remembers what it was asked about.</summary>
internal sealed class FixedChapterSuggester(params ChapterSuggestion[] suggestions) : IChapterSuggester
{
    public BookText? Text { get; private set; }

    public string? BookTitle { get; private set; }

    public IReadOnlyList<ChapterSuggestion> Suggest(BookText text, string bookTitle)
    {
        Text = text;
        BookTitle = bookTitle;

        return suggestions;
    }
}
