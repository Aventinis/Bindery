using Bindery.Core.Models;
using Bindery.Core.Storage;
using Bindery.Storage.Tests.Infrastructure;

namespace Bindery.Storage.Tests.Maintenance;

/// <summary>
/// Simulates each crash point of the storage layer and checks that the clean-up removes exactly what no
/// row refers to.
/// </summary>
public sealed class StorageMaintenanceTests : IDisposable
{
    private static readonly DateTime _oldWriteTime = new(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private readonly TestStorage _storage = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static DateTimeOffset AppStart => new(2025, 6, 1, 0, 0, 0, TimeSpan.Zero);

    private IStorageMaintenance Maintenance => _storage.Get<IStorageMaintenance>();

    public void Dispose() => _storage.Dispose();

    [Fact]
    public async Task CleanUpAsync_DoesNothingWithoutBooksDirectory()
    {
        var result = await Maintenance.CleanUpAsync(AppStart, Ct);

        Assert.Equal(StorageCleanupResult.Empty, result);
    }

    [Fact]
    public async Task CleanUpAsync_KeepsFilesOfExistingRows()
    {
        var (book, capture, left, _) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        var paths = new[]
        {
            _storage.Files.FindFile(book.Id, BookFileKind.Capture, capture.Id)!,
            await WriteOldFileAsync(book.Id, BookFileKind.Thumbnail, capture.Id),
            await WriteOldFileAsync(book.Id, BookFileKind.Thumbnail, left.Id),
            await WriteOldFileAsync(book.Id, BookFileKind.Page, left.Id),
        };
        File.SetLastWriteTimeUtc(paths[0], _oldWriteTime);

        var result = await Maintenance.CleanUpAsync(AppStart, Ct);

        Assert.Equal(StorageCleanupResult.Empty, result);
        Assert.All(paths, path => Assert.True(File.Exists(path)));
    }

    [Fact]
    public async Task CleanUpAsync_DeletesCaptureImageWrittenBeforeItsRow()
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);
        var orphan = await WriteOldFileAsync(book.Id, BookFileKind.Capture, Guid.CreateVersion7());

        var result = await Maintenance.CleanUpAsync(AppStart, Ct);

        Assert.Equal(1, result.DeletedFiles);
        Assert.False(File.Exists(orphan));
    }

    [Fact]
    public async Task CleanUpAsync_DeletesPageAndPreviewFilesWithoutRows()
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);
        var page = await WriteOldFileAsync(book.Id, BookFileKind.Page, Guid.CreateVersion7());
        var preview = await WriteOldFileAsync(book.Id, BookFileKind.Thumbnail, Guid.CreateVersion7());

        var result = await Maintenance.CleanUpAsync(AppStart, Ct);

        Assert.Equal(2, result.DeletedFiles);
        Assert.False(File.Exists(page));
        Assert.False(File.Exists(preview));
    }

    [Fact]
    public async Task CleanUpAsync_DeletesDirectoryOfDeletedBook()
    {
        var orphanBookId = Guid.CreateVersion7();
        await WriteOldFileAsync(orphanBookId, BookFileKind.Capture, Guid.CreateVersion7());

        var result = await Maintenance.CleanUpAsync(AppStart, Ct);

        Assert.Equal(1, result.DeletedBookDirectories);
        Assert.False(Directory.Exists(_storage.Files.GetBookDirectory(orphanBookId)));
    }

    [Fact]
    public async Task CleanUpAsync_DeletesLeftoverTemporaryFiles()
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);
        var captures = await TestData.AppendCapturesAsync(_storage, book.Id, 1, Ct);
        var image = _storage.Files.FindFile(book.Id, BookFileKind.Capture, captures[0].Id)!;
        var temporary = image + ".tmp";
        await File.WriteAllBytesAsync(temporary, [1, 2, 3], Ct);
        File.SetLastWriteTimeUtc(temporary, _oldWriteTime);

        var result = await Maintenance.CleanUpAsync(AppStart, Ct);

        Assert.Equal(1, result.DeletedFiles);
        Assert.False(File.Exists(temporary));
        Assert.True(File.Exists(image));
    }

    [Fact]
    public async Task CleanUpAsync_KeepsOrphansWrittenAfterTheCutoff()
    {
        // A capture whose image is already written while its row is still being inserted.
        var book = await _storage.Books.CreateAsync("Book", Ct);
        var orphanBookId = Guid.CreateVersion7();
        var inFlight = await WriteFileAsync(book.Id, BookFileKind.Capture, Guid.CreateVersion7());
        var inFlightBook = await WriteFileAsync(orphanBookId, BookFileKind.Capture, Guid.CreateVersion7());

        var result = await Maintenance.CleanUpAsync(DateTimeOffset.UtcNow.AddMinutes(-1), Ct);

        Assert.Equal(StorageCleanupResult.Empty, result);
        Assert.True(File.Exists(inFlight));
        Assert.True(File.Exists(inFlightBook));
    }

    [Fact]
    public async Task CleanUpAsync_IgnoresDirectoriesThatAreNoBooks()
    {
        var foreign = Path.Combine(_storage.RootDirectory, "books", "notes");
        Directory.CreateDirectory(foreign);
        var file = Path.Combine(foreign, "readme.txt");
        await File.WriteAllTextAsync(file, "keep", Ct);
        File.SetLastWriteTimeUtc(file, _oldWriteTime);

        var result = await Maintenance.CleanUpAsync(AppStart, Ct);

        Assert.Equal(StorageCleanupResult.Empty, result);
        Assert.True(File.Exists(file));
    }

    [Fact]
    public async Task CleanUpAsync_KeepsExportsOfExistingBooks()
    {
        var book = await _storage.Books.CreateAsync("Book", Ct);
        var export = await WriteOldFileAsync(book.Id, BookFileKind.Export, Guid.CreateVersion7(), ".epub");

        var result = await Maintenance.CleanUpAsync(AppStart, Ct);

        Assert.Equal(StorageCleanupResult.Empty, result);
        Assert.True(File.Exists(export));
    }

    [Fact]
    public async Task CleanUpAsync_DeletesPagesFilesLeftByModeChange()
    {
        var (book, capture, left, right) = await TestData.CreateBookWithPagesAsync(_storage, Ct);
        await _storage.Captures.SetModeAsync(capture.Id, CaptureMode.SinglePage, Ct);
        var leftover = await WriteOldFileAsync(book.Id, BookFileKind.Page, left.Id);

        var result = await Maintenance.CleanUpAsync(AppStart, Ct);

        Assert.Equal(1, result.DeletedFiles);
        Assert.False(File.Exists(leftover));
        Assert.Null(await _storage.Pages.GetAsync(right.Id, Ct));
    }

    private async Task<string> WriteOldFileAsync(Guid bookId, BookFileKind kind, Guid fileId, string extension = ".jpg")
    {
        var path = await WriteFileAsync(bookId, kind, fileId, extension);
        File.SetLastWriteTimeUtc(path, _oldWriteTime);

        return path;
    }

    private async Task<string> WriteFileAsync(Guid bookId, BookFileKind kind, Guid fileId, string extension = ".jpg")
    {
        using var content = TestData.Image();

        return await _storage.Files.WriteFileAsync(bookId, kind, fileId, extension, content, Ct);
    }
}
