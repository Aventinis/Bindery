using Bindery.Core.Storage;
using Bindery.Storage.Tests.Infrastructure;

namespace Bindery.Storage.Tests.Repositories;

public sealed class WordDismissalRepositoryTests : IDisposable
{
    private readonly TestStorage _storage = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _storage.Dispose();

    [Fact]
    public async Task GetByBookAsync_IsEmptyForANewBook()
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);

        Assert.Empty(await _storage.WordDismissals.GetByBookAsync(book.Id, Ct));
    }

    [Fact]
    public async Task AddAsync_KeepsTheWordsPerBook()
    {
        var first = await _storage.Books.CreateAsync("First", Ct);
        var second = await _storage.Books.CreateAsync("Second", Ct);

        await _storage.WordDismissals.AddAsync(first.Id, "Mutter", Ct);
        await _storage.WordDismissals.AddAsync(first.Id, "Brüder", Ct);
        await _storage.WordDismissals.AddAsync(second.Id, "Anna", Ct);

        Assert.Equal(["Brüder", "Mutter"], await _storage.WordDismissals.GetByBookAsync(first.Id, Ct));
        Assert.Equal(["Anna"], await _storage.WordDismissals.GetByBookAsync(second.Id, Ct));
    }

    [Fact]
    public async Task AddAsync_IgnoresTheSameWordInAnotherCase()
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);

        await _storage.WordDismissals.AddAsync(book.Id, "Mutter", Ct);
        await _storage.WordDismissals.AddAsync(book.Id, "mutter", Ct);

        Assert.Equal(["Mutter"], await _storage.WordDismissals.GetByBookAsync(book.Id, Ct));
    }

    [Fact]
    public async Task AddAsync_TrimsTheWord()
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);

        await _storage.WordDismissals.AddAsync(book.Id, " Mutter ", Ct);

        Assert.Equal(["Mutter"], await _storage.WordDismissals.GetByBookAsync(book.Id, Ct));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task AddAsync_RejectsAnEmptyWord(string word)
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);

        await Assert.ThrowsAsync<ArgumentException>(() => _storage.WordDismissals.AddAsync(book.Id, word, Ct));
    }

    [Fact]
    public async Task AddAsync_ThrowsForAMissingBook()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(
            () => _storage.WordDismissals.AddAsync(Guid.CreateVersion7(), "Mutter", Ct));
    }

    [Fact]
    public async Task DeletingTheBookRemovesItsWords()
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);
        await _storage.WordDismissals.AddAsync(book.Id, "Mutter", Ct);

        await _storage.Books.DeleteAsync(book.Id, Ct);

        Assert.Empty(await _storage.WordDismissals.GetByBookAsync(book.Id, Ct));
    }
}
