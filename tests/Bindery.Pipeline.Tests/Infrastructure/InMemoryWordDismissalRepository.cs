using Bindery.Core.Storage;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>Keeps the words the user kept per book in memory.</summary>
internal sealed class InMemoryWordDismissalRepository : IWordDismissalRepository
{
    public Dictionary<Guid, List<string>> Words { get; } = [];

    public Task<IReadOnlyList<string>> GetByBookAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<string> words = Words.TryGetValue(bookId, out var list) ? [.. list] : [];

        return Task.FromResult(words);
    }

    public Task AddAsync(Guid bookId, string word, CancellationToken cancellationToken = default)
    {
        if (!Words.TryGetValue(bookId, out var list))
        {
            list = [];
            Words[bookId] = list;
        }

        list.Add(word);

        return Task.CompletedTask;
    }
}
