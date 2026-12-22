using Bindery.Core.Storage;
using Bindery.Storage.Tests.Infrastructure;

namespace Bindery.Storage.Tests.Files;

public sealed class BookFileStoreTests : IDisposable
{
    private readonly TestStorage _storage = new();
    private readonly Guid _bookId = Guid.NewGuid();
    private readonly Guid _fileId = Guid.NewGuid();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private IBookFileStore Files => _storage.Files;

    public void Dispose() => _storage.Dispose();

    [Theory]
    [InlineData(BookFileKind.Capture, "captures")]
    [InlineData(BookFileKind.Page, "pages")]
    [InlineData(BookFileKind.Thumbnail, "thumbs")]
    [InlineData(BookFileKind.Export, "export")]
    public void GetFilePath_FollowsTheBookLayout(BookFileKind kind, string folder)
    {
        var path = Files.GetFilePath(_bookId, kind, _fileId, ".jpg");

        var expected = Path.Combine(_storage.RootDirectory, "books", _bookId.ToString("D"), folder, _fileId.ToString("D") + ".jpg");
        Assert.Equal(expected, path);
    }

    [Theory]
    [InlineData("jpg")]
    [InlineData(".")]
    [InlineData("./../x")]
    [InlineData(".j/g")]
    [InlineData(".toolongextension")]
    public void GetFilePath_RejectsInvalidExtensions(string extension)
    {
        Assert.Throws<ArgumentException>(() => Files.GetFilePath(_bookId, BookFileKind.Capture, _fileId, extension));
    }

    [Fact]
    public async Task WriteFileAsync_StoresContentWithoutLeavingTemporaryFiles()
    {
        using var content = TestData.Image(marker: 7);

        var path = await Files.WriteFileAsync(_bookId, BookFileKind.Capture, _fileId, ".jpg", content, Ct);

        Assert.Equal(content.ToArray(), await File.ReadAllBytesAsync(path, Ct));
        Assert.Equal([path], Directory.GetFiles(Files.GetDirectory(_bookId, BookFileKind.Capture)));
        Assert.Equal(path, Files.FindFile(_bookId, BookFileKind.Capture, _fileId));
    }

    [Fact]
    public async Task WriteFileAsync_ReplacesExistingFile()
    {
        using var first = TestData.Image(marker: 1);
        using var second = TestData.Image(marker: 2);
        await Files.WriteFileAsync(_bookId, BookFileKind.Page, _fileId, ".png", first, Ct);

        var path = await Files.WriteFileAsync(_bookId, BookFileKind.Page, _fileId, ".png", second, Ct);

        Assert.Equal(second.ToArray(), await File.ReadAllBytesAsync(path, Ct));
    }

    [Fact]
    public async Task WriteFileAsync_InterruptedWrite_LeavesNoFileBehind()
    {
        using var content = new FailingStream(bytesBeforeFailure: 100_000);

        await Assert.ThrowsAsync<IOException>(
            () => Files.WriteFileAsync(_bookId, BookFileKind.Capture, _fileId, ".jpg", content, Ct));

        Assert.Null(Files.FindFile(_bookId, BookFileKind.Capture, _fileId));
        Assert.Empty(Directory.GetFiles(Files.GetDirectory(_bookId, BookFileKind.Capture)));
    }

    [Fact]
    public async Task InterruptedOverwrite_KeepsThePreviousFile()
    {
        using var original = TestData.Image(marker: 3);
        var path = await Files.WriteFileAsync(_bookId, BookFileKind.Capture, _fileId, ".jpg", original, Ct);
        using var failing = new FailingStream(bytesBeforeFailure: 10);

        await Assert.ThrowsAsync<IOException>(
            () => Files.WriteFileAsync(_bookId, BookFileKind.Capture, _fileId, ".jpg", failing, Ct));

        Assert.Equal(original.ToArray(), await File.ReadAllBytesAsync(path, Ct));
    }

    [Fact]
    public async Task DeleteFiles_RemovesAllFilesOfTheEntityOnly()
    {
        var otherId = Guid.NewGuid();
        await WriteAsync(BookFileKind.Page, _fileId, ".png");
        await WriteAsync(BookFileKind.Page, _fileId, ".jpg");
        await WriteAsync(BookFileKind.Page, otherId, ".png");
        var leftover = Files.GetFilePath(_bookId, BookFileKind.Page, _fileId, ".png") + ".tmp";
        await File.WriteAllTextAsync(leftover, "partial", Ct);

        Files.DeleteFiles(_bookId, BookFileKind.Page, _fileId);

        Assert.Null(Files.FindFile(_bookId, BookFileKind.Page, _fileId));
        Assert.False(File.Exists(leftover));
        Assert.NotNull(Files.FindFile(_bookId, BookFileKind.Page, otherId));
    }

    [Fact]
    public void DeleteFiles_IgnoresMissingDirectories()
    {
        Files.DeleteFiles(_bookId, BookFileKind.Thumbnail, _fileId);

        Assert.False(Directory.Exists(Files.GetBookDirectory(_bookId)));
    }

    [Fact]
    public async Task DeleteBookFiles_RemovesTheWholeBookDirectory()
    {
        await WriteAsync(BookFileKind.Capture, _fileId, ".jpg");
        await WriteAsync(BookFileKind.Export, Guid.NewGuid(), ".epub");

        Files.DeleteBookFiles(_bookId);
        Files.DeleteBookFiles(_bookId);

        Assert.False(Directory.Exists(Files.GetBookDirectory(_bookId)));
    }

    private async Task WriteAsync(BookFileKind kind, Guid fileId, string extension)
    {
        using var content = TestData.Image();
        await Files.WriteFileAsync(_bookId, kind, fileId, extension, content, Ct);
    }

    [Fact]
    public async Task GetFiles_ReturnsFilesByIdWithoutTemporaryOrForeignFiles()
    {
        var other = Guid.NewGuid();
        using var first = TestData.Image();
        using var second = TestData.Image();
        var firstPath = await Files.WriteFileAsync(_bookId, BookFileKind.Thumbnail, _fileId, ".jpg", first, Ct);
        var secondPath = await Files.WriteFileAsync(_bookId, BookFileKind.Thumbnail, other, ".png", second, Ct);
        var directory = Files.GetDirectory(_bookId, BookFileKind.Thumbnail);
        await File.WriteAllTextAsync(Path.Combine(directory, Guid.NewGuid() + ".jpg.tmp"), "partial", Ct);
        await File.WriteAllTextAsync(Path.Combine(directory, "notes.txt"), "foreign", Ct);

        var result = Files.GetFiles(_bookId, BookFileKind.Thumbnail);

        Assert.Equal(2, result.Count);
        Assert.Equal(firstPath, result[_fileId]);
        Assert.Equal(secondPath, result[other]);
    }

    [Fact]
    public void GetFiles_IsEmptyWhenDirectoryDoesNotExist()
    {
        Assert.Empty(Files.GetFiles(_bookId, BookFileKind.Page));
    }
}
