using Bindery.Core.Reading;
using Bindery.Core.Storage;
using Bindery.Storage.Tests.Infrastructure;

namespace Bindery.Storage.Tests.Repositories;

public sealed class ReadingPositionRepositoryTests : IDisposable
{
    private readonly TestStorage _storage = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _storage.Dispose();

    [Fact]
    public async Task GetAsync_ReturnsNullForABookNeverRead()
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);

        Assert.Null(await _storage.ReadingPositions.GetAsync(book.Id, Ct));
    }

    [Fact]
    public async Task SetAsync_StoresThePosition()
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);
        var position = new ReadingPosition(book.Id, 412, 37, 0.35);

        await _storage.ReadingPositions.SetAsync(position, Ct);

        Assert.Equal(position, await _storage.ReadingPositions.GetAsync(book.Id, Ct));
    }

    [Fact]
    public async Task SetAsync_ReplacesThePreviousPosition()
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);
        await _storage.ReadingPositions.SetAsync(new ReadingPosition(book.Id, 3, 0, 0.01), Ct);
        var later = new ReadingPosition(book.Id, 900, 120, 0.8);

        await _storage.ReadingPositions.SetAsync(later, Ct);

        Assert.Equal(later, await _storage.ReadingPositions.GetAsync(book.Id, Ct));
    }

    [Fact]
    public async Task SetAsync_KeepsThePositionsOfBooksApart()
    {
        var first = await _storage.Books.CreateAsync("First", Ct);
        var second = await _storage.Books.CreateAsync("Second", Ct);

        await _storage.ReadingPositions.SetAsync(new ReadingPosition(first.Id, 1, 0, 0.1), Ct);
        await _storage.ReadingPositions.SetAsync(new ReadingPosition(second.Id, 2, 0, 0.2), Ct);

        Assert.Equal(1, (await _storage.ReadingPositions.GetAsync(first.Id, Ct))!.Paragraph);
        Assert.Equal(2, (await _storage.ReadingPositions.GetAsync(second.Id, Ct))!.Paragraph);
    }

    [Theory]
    [InlineData(-1, 0, 0.5)]
    [InlineData(0, -1, 0.5)]
    [InlineData(0, 0, -0.1)]
    [InlineData(0, 0, 1.1)]
    [InlineData(0, 0, double.NaN)]
    public async Task SetAsync_RejectsValuesOutOfRange(int paragraph, int offset, double progress)
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => _storage.ReadingPositions.SetAsync(new ReadingPosition(book.Id, paragraph, offset, progress), Ct));
    }

    [Fact]
    public async Task SetAsync_ThrowsForUnknownBooks()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(
            () => _storage.ReadingPositions.SetAsync(ReadingPosition.Start(Guid.CreateVersion7()), Ct));
    }

    [Fact]
    public async Task DeletingTheBook_DeletesItsPosition()
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);
        await _storage.ReadingPositions.SetAsync(new ReadingPosition(book.Id, 5, 2, 0.5), Ct);

        await _storage.Books.DeleteAsync(book.Id, Ct);

        Assert.Null(await _storage.ReadingPositions.GetAsync(book.Id, Ct));
    }
}
