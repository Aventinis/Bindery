using Bindery.Core.Models;
using Bindery.Core.Storage;
using Bindery.Core.Text;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>
/// Keeps chapters in a list in the order they were added; the reading order of their pages is not known here.
/// Remembers the suggestions it was last given.
/// </summary>
internal sealed class InMemoryChapterRepository : IChapterRepository
{
    public List<Chapter> Chapters { get; } = [];

    public List<IReadOnlyList<ChapterSuggestion>> SuggestionCalls { get; } = [];

    public Task<Chapter> AddAsync(
        Guid startPageId,
        int startParagraph,
        string title,
        ChapterLevel? level = null,
        CancellationToken cancellationToken = default)
    {
        var existing = Chapters.Find(chapter => chapter.StartPageId == startPageId && chapter.StartParagraph == startParagraph);

        if (existing?.Source == ChapterSource.User)
        {
            throw new InvalidOperationException("A chapter already starts there.");
        }

        if (existing is not null)
        {
            Chapters.Remove(existing);
        }

        var chapter = new Chapter(
            Guid.CreateVersion7(),
            Guid.Empty,
            title,
            startPageId,
            startParagraph,
            ChapterSource.User,
            level ?? existing?.Level ?? ChapterLevel.Chapter);
        Chapters.Add(chapter);

        return Task.FromResult(chapter);
    }

    public Task<IReadOnlyList<Chapter>> GetByBookAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Chapter> result = [.. Chapters];

        return Task.FromResult(result);
    }

    public Task<Chapter> RenameAsync(Guid chapterId, string title, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }

    public Task<Chapter> SetLevelAsync(Guid chapterId, ChapterLevel level, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }

    public Task<bool> DeleteAsync(Guid chapterId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Chapters.RemoveAll(chapter => chapter.Id == chapterId) > 0);
    }

    public Task ReplaceSuggestionsAsync(
        Guid bookId,
        IReadOnlyList<ChapterSuggestion> suggestions,
        CancellationToken cancellationToken = default)
    {
        SuggestionCalls.Add(suggestions);
        Chapters.RemoveAll(chapter => chapter.Source == ChapterSource.Suggested);

        foreach (var suggestion in suggestions)
        {
            Chapters.Add(new Chapter(
                Guid.CreateVersion7(),
                bookId,
                suggestion.Title,
                suggestion.PageId,
                suggestion.Paragraph,
                ChapterSource.Suggested,
                suggestion.Level));
        }

        return Task.CompletedTask;
    }
}
