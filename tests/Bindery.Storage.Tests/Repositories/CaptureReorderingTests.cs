using Bindery.Core.Models;
using Bindery.Storage.Tests.Infrastructure;

namespace Bindery.Storage.Tests.Repositories;

/// <summary>
/// Reordering in a thick book: positions must stay contiguous and in the expected order.
/// </summary>
public sealed class CaptureReorderingTests : IDisposable
{
    private const int CaptureCount = 1000;

    private readonly TestStorage _storage = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _storage.Dispose();

    [Fact]
    public async Task ThousandCaptures_StayContiguousThroughMovesInsertsAndDeletes()
    {
        var book = await _storage.Books.CreateAsync("Thick book", Ct);
        var expected = TestData.Ids(await TestData.AppendCapturesAsync(_storage, book.Id, CaptureCount, Ct)).ToList();

        await MoveAsync(expected, from: 0, to: CaptureCount - 1);
        await MoveAsync(expected, from: CaptureCount - 1, to: 0);
        await MoveAsync(expected, from: 10, to: 900);
        await InsertAsync(book.Id, expected, position: 500);
        await DeleteAsync(expected, position: 250);

        var captures = await _storage.Captures.GetByBookAsync(book.Id, Ct);
        Assert.Equal(expected, TestData.Ids(captures));
        Assert.Equal(Enumerable.Range(0, CaptureCount), captures.Select(capture => capture.Position));
    }

    private async Task MoveAsync(List<Guid> expected, int from, int to)
    {
        var id = expected[from];
        await _storage.Captures.MoveAsync(id, to, Ct);

        expected.RemoveAt(from);
        expected.Insert(to, id);
    }

    private async Task InsertAsync(Guid bookId, List<Guid> expected, int position)
    {
        using var image = TestData.Image();
        var inserted = await _storage.Captures.InsertAsync(bookId, position, CaptureMode.DoublePage, image, Ct);

        expected.Insert(position, inserted.Id);
    }

    private async Task DeleteAsync(List<Guid> expected, int position)
    {
        await _storage.Captures.DeleteAsync(expected[position], Ct);

        expected.RemoveAt(position);
    }
}
