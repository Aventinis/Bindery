using Bindery.Core.Models;
using Bindery.Core.Storage;
using Bindery.Storage.Tests.Infrastructure;

namespace Bindery.Storage.Tests.Repositories;

public sealed class CaptureRepositoryTests : IDisposable
{
    private readonly TestStorage _storage = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _storage.Dispose();

    [Fact]
    public async Task AppendAsync_AssignsConsecutivePositions()
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);

        var captures = await TestData.AppendCapturesAsync(_storage, book.Id, 3, Ct);

        Assert.Equal([0, 1, 2], captures.Select(capture => capture.Position));
        Assert.Equal(captures, await _storage.Captures.GetByBookAsync(book.Id, Ct));
    }

    [Fact]
    public async Task AppendAsync_StoresImageFile()
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);
        using var image = TestData.Image(marker: 42);

        var capture = await _storage.Captures.AppendAsync(book.Id, CaptureMode.SinglePage, image, Ct);

        var path = _storage.Files.FindFile(book.Id, BookFileKind.Capture, capture.Id);
        Assert.NotNull(path);
        Assert.EndsWith(".jpg", path, StringComparison.Ordinal);
        Assert.Equal(image.ToArray(), await File.ReadAllBytesAsync(path, Ct));
        Assert.Equal(CaptureMode.SinglePage, capture.Mode);
    }

    [Fact]
    public async Task AppendAsync_ThrowsForUnknownBookWithoutWritingFiles()
    {
        var unknownBookId = Guid.NewGuid();
        using var image = TestData.Image();

        await Assert.ThrowsAsync<EntityNotFoundException>(
            () => _storage.Captures.AppendAsync(unknownBookId, CaptureMode.DoublePage, image, Ct));

        Assert.False(Directory.Exists(_storage.Files.GetBookDirectory(unknownBookId)));
    }

    [Fact]
    public async Task InsertAsync_InTheMiddle_ShiftsLaterCaptures()
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);
        var existing = await TestData.AppendCapturesAsync(_storage, book.Id, 3, Ct);
        using var image = TestData.Image();

        var inserted = await _storage.Captures.InsertAsync(book.Id, 1, CaptureMode.DoublePage, image, Ct);

        var captures = await _storage.Captures.GetByBookAsync(book.Id, Ct);
        Assert.Equal(1, inserted.Position);
        Assert.Equal([existing[0].Id, inserted.Id, existing[1].Id, existing[2].Id], TestData.Ids(captures));
        Assert.Equal([0, 1, 2, 3], captures.Select(capture => capture.Position));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public async Task InsertAsync_AtStartOrEnd_IsAllowed(int position)
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);
        await TestData.AppendCapturesAsync(_storage, book.Id, 2, Ct);
        using var image = TestData.Image();

        var inserted = await _storage.Captures.InsertAsync(book.Id, position, CaptureMode.DoublePage, image, Ct);

        var captures = await _storage.Captures.GetByBookAsync(book.Id, Ct);
        Assert.Equal(inserted.Id, captures[position].Id);
        Assert.Equal([0, 1, 2], captures.Select(capture => capture.Position));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(3)]
    public async Task InsertAsync_RejectsPositionOutsideRangeWithoutLeavingFiles(int position)
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);
        await TestData.AppendCapturesAsync(_storage, book.Id, 2, Ct);
        using var image = TestData.Image();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => _storage.Captures.InsertAsync(book.Id, position, CaptureMode.DoublePage, image, Ct));

        var captureFiles = Directory.GetFiles(_storage.Files.GetDirectory(book.Id, BookFileKind.Capture));
        Assert.Equal(2, captureFiles.Length);
        Assert.Equal(2, (await _storage.Captures.GetByBookAsync(book.Id, Ct)).Count);
    }

    [Theory]
    [InlineData(0, 3, new[] { 1, 2, 3, 0 })]
    [InlineData(3, 0, new[] { 3, 0, 1, 2 })]
    [InlineData(1, 2, new[] { 0, 2, 1, 3 })]
    [InlineData(2, 2, new[] { 0, 1, 2, 3 })]
    public async Task MoveAsync_ReordersCaptures(int from, int to, int[] expectedOriginalOrder)
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);
        var original = await TestData.AppendCapturesAsync(_storage, book.Id, 4, Ct);

        await _storage.Captures.MoveAsync(original[from].Id, to, Ct);

        var captures = await _storage.Captures.GetByBookAsync(book.Id, Ct);
        Assert.Equal(expectedOriginalOrder.Select(index => original[index].Id), TestData.Ids(captures));
        Assert.Equal([0, 1, 2, 3], captures.Select(capture => capture.Position));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(2)]
    public async Task MoveAsync_RejectsPositionOutsideRange(int position)
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);
        var captures = await TestData.AppendCapturesAsync(_storage, book.Id, 2, Ct);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => _storage.Captures.MoveAsync(captures[0].Id, position, Ct));
    }

    [Fact]
    public async Task MoveAsync_ThrowsForUnknownCapture()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(() => _storage.Captures.MoveAsync(Guid.NewGuid(), 0, Ct));
    }

    [Fact]
    public async Task SetModeAsync_ChangesMode()
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);
        var captures = await TestData.AppendCapturesAsync(_storage, book.Id, 1, Ct);

        await _storage.Captures.SetModeAsync(captures[0].Id, CaptureMode.SinglePage, Ct);

        Assert.Equal(CaptureMode.SinglePage, (await _storage.Captures.GetAsync(captures[0].Id, Ct))?.Mode);
    }

    [Fact]
    public async Task SetModeAsync_DeletesPagesAndTheirFilesWhenModeChanges()
    {
        var (book, capture, left, right) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        var pageFile = await WriteFileAsync(book.Id, BookFileKind.Page, left.Id);

        await _storage.Captures.SetModeAsync(capture.Id, CaptureMode.SinglePage, Ct);

        Assert.Empty(await _storage.Pages.GetByBookAsync(book.Id, Ct));
        Assert.False(File.Exists(pageFile));
        Assert.Null(await _storage.Pages.GetAsync(right.Id, Ct));
    }

    [Fact]
    public async Task SetModeAsync_KeepsPagesWhenModeStaysTheSame()
    {
        var (book, capture, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        var pageFile = await WriteFileAsync(book.Id, BookFileKind.Page, left.Id);

        await _storage.Captures.SetModeAsync(capture.Id, CaptureMode.DoublePage, Ct);

        Assert.Equal(2, (await _storage.Pages.GetByBookAsync(book.Id, Ct)).Count);
        Assert.True(File.Exists(pageFile));
    }

    [Fact]
    public async Task ReorderAsync_AppliesTheNewOrder()
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);
        var ids = TestData.Ids(await TestData.AppendCapturesAsync(_storage, book.Id, 4, Ct));
        Guid[] reordered = [ids[2], ids[0], ids[3], ids[1]];

        await _storage.Captures.ReorderAsync(book.Id, reordered, Ct);

        var captures = await _storage.Captures.GetByBookAsync(book.Id, Ct);
        Assert.Equal(reordered, TestData.Ids(captures));
        Assert.Equal([0, 1, 2, 3], captures.Select(capture => capture.Position));
    }

    [Fact]
    public async Task ReorderAsync_AcceptsEmptyBook()
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);

        await _storage.Captures.ReorderAsync(book.Id, [], Ct);

        Assert.Empty(await _storage.Captures.GetByBookAsync(book.Id, Ct));
    }

    [Fact]
    public async Task ReorderAsync_RejectsMissingDuplicateOrForeignCaptures()
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);
        var other = await _storage.Books.CreateAsync("Other", Ct);
        var ids = TestData.Ids(await TestData.AppendCapturesAsync(_storage, book.Id, 3, Ct));
        var foreign = TestData.Ids(await TestData.AppendCapturesAsync(_storage, other.Id, 1, Ct))[0];

        await Assert.ThrowsAsync<ArgumentException>(() => _storage.Captures.ReorderAsync(book.Id, [ids[0], ids[1]], Ct));
        await Assert.ThrowsAsync<ArgumentException>(() => _storage.Captures.ReorderAsync(book.Id, [ids[0], ids[1], ids[1]], Ct));
        await Assert.ThrowsAsync<ArgumentException>(() => _storage.Captures.ReorderAsync(book.Id, [ids[0], ids[1], foreign], Ct));
        Assert.Equal(ids, TestData.Ids(await _storage.Captures.GetByBookAsync(book.Id, Ct)));
    }

    [Fact]
    public async Task SetModeAsync_ThrowsForUnknownCapture()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(
            () => _storage.Captures.SetModeAsync(Guid.NewGuid(), CaptureMode.SinglePage, Ct));
    }

    [Fact]
    public async Task DeleteAsync_InTheMiddle_ClosesGapAndRemovesFiles()
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);
        var captures = await TestData.AppendCapturesAsync(_storage, book.Id, 3, Ct);
        var deleted = captures[1];
        var pages = await _storage.Pages.SetPagesForCaptureAsync(deleted.Id, [PageSide.Left, PageSide.Right], Ct);
        await WriteFileAsync(book.Id, BookFileKind.Thumbnail, deleted.Id);
        await WriteFileAsync(book.Id, BookFileKind.Page, pages[0].Id);

        Assert.True(await _storage.Captures.DeleteAsync(deleted.Id, Ct));

        var remaining = await _storage.Captures.GetByBookAsync(book.Id, Ct);
        Assert.Equal([captures[0].Id, captures[2].Id], TestData.Ids(remaining));
        Assert.Equal([0, 1], remaining.Select(capture => capture.Position));
        Assert.Empty(await _storage.Pages.GetByBookAsync(book.Id, Ct));
        Assert.Null(_storage.Files.FindFile(book.Id, BookFileKind.Capture, deleted.Id));
        Assert.Null(_storage.Files.FindFile(book.Id, BookFileKind.Thumbnail, deleted.Id));
        Assert.Null(_storage.Files.FindFile(book.Id, BookFileKind.Page, pages[0].Id));
        Assert.NotNull(_storage.Files.FindFile(book.Id, BookFileKind.Capture, captures[0].Id));
    }

    [Fact]
    public async Task DeleteAsync_ReturnsFalseForUnknownCapture()
    {
        Assert.False(await _storage.Captures.DeleteAsync(Guid.NewGuid(), Ct));
    }

    private async Task<string> WriteFileAsync(Guid bookId, BookFileKind kind, Guid fileId)
    {
        using var content = TestData.Image();

        return await _storage.Files.WriteFileAsync(bookId, kind, fileId, ".jpg", content, Ct);
    }
}
