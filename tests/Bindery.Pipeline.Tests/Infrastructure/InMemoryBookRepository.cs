using Bindery.Core.Models;
using Bindery.Core.Storage;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>Keeps books in a dictionary, listed in the order they were added.</summary>
internal sealed class InMemoryBookRepository : IBookRepository
{
    private readonly Dictionary<Guid, Book> _books = [];

    /// <summary>Stores a book with the given id and title directly.</summary>
    public Book Add(Guid bookId, string title = "Book", Guid? coverPageId = null, string? language = null)
    {
        var book = new Book(bookId, title, null, language, BookStatus.Scanning, coverPageId, DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch);
        _books[bookId] = book;

        return book;
    }

    public Task<Book> CreateAsync(string title, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Add(Guid.CreateVersion7(), title));
    }

    public Task<Book?> GetAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_books.GetValueOrDefault(bookId));
    }

    public Task<IReadOnlyList<Book>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Book> result = [.. _books.Values];

        return Task.FromResult(result);
    }

    public Task<Book> UpdateAsync(Book book, CancellationToken cancellationToken = default)
    {
        if (!_books.ContainsKey(book.Id))
        {
            throw new EntityNotFoundException(nameof(Book), book.Id);
        }

        _books[book.Id] = book;

        return Task.FromResult(book);
    }

    public Task<bool> DeleteAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_books.Remove(bookId));
    }
}
