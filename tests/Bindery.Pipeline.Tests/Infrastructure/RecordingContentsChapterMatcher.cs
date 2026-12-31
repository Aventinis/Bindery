using Bindery.Core.Text;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>Remembers what it was asked to match and returns the suggestions with an entry's mark on their titles.</summary>
internal sealed class RecordingContentsChapterMatcher : IContentsChapterMatcher
{
    public IReadOnlyList<Guid>? PageOrder { get; private set; }

    public IReadOnlyList<ContentsEntry>? Contents { get; private set; }

    public IReadOnlyList<ChapterSuggestion> Match(
        BookText text,
        IReadOnlyList<Guid> pageOrder,
        IReadOnlyList<ContentsEntry> contents,
        IReadOnlyList<ChapterSuggestion> suggestions)
    {
        PageOrder = pageOrder;
        Contents = contents;

        return [.. suggestions.Select(suggestion => suggestion with { Title = suggestion.Title + " (checked)" })];
    }
}
