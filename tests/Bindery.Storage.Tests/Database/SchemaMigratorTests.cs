using Bindery.Core.Models;
using Bindery.Storage.Database;
using Bindery.Storage.Database.Migrations;
using Bindery.Storage.Tests.Infrastructure;
using Microsoft.Data.Sqlite;

namespace Bindery.Storage.Tests.Database;

public sealed class SchemaMigratorTests : IDisposable
{
    private readonly TestStorage _storage = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _storage.Dispose();

    [Fact]
    public async Task FirstUse_CreatesDatabaseAtLatestVersionWithWriteAheadLog()
    {
        await _storage.Books.GetAllAsync(Ct);

        await using var connection = await OpenRawConnectionAsync();

        Assert.Equal(MigrationCatalog.All.Count, await SchemaMigrator.GetVersionAsync(connection, Ct));
        Assert.Equal("wal", await QueryStringAsync(connection, "PRAGMA journal_mode;"));
        Assert.Equal(
            ["books", "capture_splits", "captures", "chapter_dismissals", "chapters", "page_layouts", "page_pictures", "page_texts", "pages", "reader_settings", "reading_positions", "word_dismissals"],
            await QueryTableNamesAsync(connection));
    }

    [Fact]
    public async Task MigrateAsync_OnUpToDateDatabase_ChangesNothing()
    {
        await _storage.Books.CreateAsync("Existing", Ct);
        await using var connection = await OpenRawConnectionAsync();

        await new SchemaMigrator(MigrationCatalog.All).MigrateAsync(connection, Ct);

        Assert.Equal(MigrationCatalog.All.Count, await SchemaMigrator.GetVersionAsync(connection, Ct));
        Assert.Single(await _storage.Books.GetAllAsync(Ct));
    }

    [Fact]
    public async Task MigrateAsync_UpgradesAVersionOneDatabaseAndKeepsItsData()
    {
        Directory.CreateDirectory(_storage.RootDirectory);
        await using (var connection = await OpenRawConnectionAsync())
        {
            await new SchemaMigrator([Migration001InitialSchema.Instance]).MigrateAsync(connection, Ct);
            await QueryStringAsync(
                connection,
                "INSERT INTO books (id, title, status, created_at, updated_at) VALUES ('0190a000-0000-7000-8000-000000000001', 'Old', 0, 0, 0);");
        }

        var books = await _storage.Books.GetAllAsync(Ct);

        await using var upgraded = await OpenRawConnectionAsync();
        Assert.Equal(MigrationCatalog.All.Count, await SchemaMigrator.GetVersionAsync(upgraded, Ct));
        Assert.Contains("capture_splits", await QueryTableNamesAsync(upgraded));
        Assert.Equal("Old", Assert.Single(books).Title);
    }

    [Fact]
    public async Task MigrateAsync_QueuesRecognizedPagesAgainForTheirLayout()
    {
        Directory.CreateDirectory(_storage.RootDirectory);
        await using (var connection = await OpenRawConnectionAsync())
        {
            await new SchemaMigrator([Migration001InitialSchema.Instance, Migration002CaptureSplits.Instance]).MigrateAsync(connection, Ct);
            await QueryStringAsync(
                connection,
                """
                INSERT INTO books (id, title, status, created_at, updated_at) VALUES ('0190a000-0000-7000-8000-00000000000b', 'Old', 0, 0, 0);
                INSERT INTO captures (id, book_id, position, mode, captured_at) VALUES ('0190a000-0000-7000-8000-00000000000c', '0190a000-0000-7000-8000-00000000000b', 0, 0, 0);
                INSERT INTO pages (id, book_id, capture_id, side, processing_state, processing_error) VALUES
                    ('0190a000-0000-7000-8000-0000000000d0', '0190a000-0000-7000-8000-00000000000b', '0190a000-0000-7000-8000-00000000000c', 1, 2, NULL),
                    ('0190a000-0000-7000-8000-0000000000e0', '0190a000-0000-7000-8000-00000000000b', '0190a000-0000-7000-8000-00000000000c', 2, 2, NULL),
                    ('0190a000-0000-7000-8000-0000000000f0', '0190a000-0000-7000-8000-00000000000b', '0190a000-0000-7000-8000-00000000000c', 0, 3, 'Engine crashed');
                INSERT INTO page_texts (page_id, text, source, confidence, updated_at) VALUES
                    ('0190a000-0000-7000-8000-0000000000d0', 'Recognized', 0, 0.9, 0),
                    ('0190a000-0000-7000-8000-0000000000e0', 'Corrected by hand', 1, NULL, 0);
                """);
        }

        await _storage.Books.GetAllAsync(Ct);

        await using var upgraded = await OpenRawConnectionAsync();
        Assert.Equal("0", await QueryStringAsync(upgraded, "SELECT processing_state FROM pages WHERE id = '0190a000-0000-7000-8000-0000000000d0';"));
        Assert.Equal("0", await QueryStringAsync(upgraded, "SELECT processing_state FROM pages WHERE id = '0190a000-0000-7000-8000-0000000000e0';"));
        Assert.Equal("3", await QueryStringAsync(upgraded, "SELECT processing_state FROM pages WHERE id = '0190a000-0000-7000-8000-0000000000f0';"));
        Assert.Equal("Corrected by hand", await QueryStringAsync(upgraded, "SELECT text FROM page_texts WHERE page_id = '0190a000-0000-7000-8000-0000000000e0';"));
        Assert.Equal("0", await QueryStringAsync(upgraded, "SELECT COUNT(*) FROM page_layouts;"));
    }

    [Fact]
    public async Task MigrateAsync_MakesExistingPagesTextWithASuggestedRole()
    {
        Directory.CreateDirectory(_storage.RootDirectory);
        await using (var connection = await OpenRawConnectionAsync())
        {
            await new SchemaMigrator(MigrationCatalog.All.Take(3).ToList()).MigrateAsync(connection, Ct);
            await QueryStringAsync(
                connection,
                """
                INSERT INTO books (id, title, status, created_at, updated_at) VALUES ('0190a000-0000-7000-8000-00000000000b', 'Old', 0, 0, 0);
                INSERT INTO captures (id, book_id, position, mode, captured_at) VALUES ('0190a000-0000-7000-8000-00000000000c', '0190a000-0000-7000-8000-00000000000b', 0, 1, 0);
                INSERT INTO pages (id, book_id, capture_id, side, processing_state, processing_error) VALUES
                    ('0190a000-0000-7000-8000-0000000000d0', '0190a000-0000-7000-8000-00000000000b', '0190a000-0000-7000-8000-00000000000c', 0, 2, NULL);
                """);
        }

        var page = await _storage.Pages.GetAsync(Guid.Parse("0190a000-0000-7000-8000-0000000000d0"), Ct);

        Assert.NotNull(page);
        Assert.Equal(PageRole.Text, page.Role);
        Assert.Equal(PageRoleSource.Suggested, page.RoleSource);
        Assert.Equal(PageProcessingState.Completed, page.ProcessingState);
    }

    [Fact]
    public async Task MigrateAsync_LetsExistingRecognizedPagesBeDerivedAgain()
    {
        Directory.CreateDirectory(_storage.RootDirectory);
        await using (var connection = await OpenRawConnectionAsync())
        {
            await new SchemaMigrator(MigrationCatalog.All.Take(7).ToList()).MigrateAsync(connection, Ct);
            await QueryStringAsync(
                connection,
                """
                INSERT INTO books (id, title, status, created_at, updated_at) VALUES ('0190a000-0000-7000-8000-00000000000b', 'Old', 0, 0, 0);
                INSERT INTO captures (id, book_id, position, mode, captured_at) VALUES ('0190a000-0000-7000-8000-00000000000c', '0190a000-0000-7000-8000-00000000000b', 0, 1, 0);
                INSERT INTO pages (id, book_id, capture_id, side, processing_state, processing_error) VALUES
                    ('0190a000-0000-7000-8000-0000000000d0', '0190a000-0000-7000-8000-00000000000b', '0190a000-0000-7000-8000-00000000000c', 0, 2, NULL);
                INSERT INTO page_layouts (page_id, image_width, image_height, layout, updated_at) VALUES
                    ('0190a000-0000-7000-8000-0000000000d0', 100, 100, '{}', 0);
                """);
        }

        var outdated = await _storage.Derivations.GetOutdatedAsync(1, 10, Ct);

        Assert.Equal(Guid.Parse("0190a000-0000-7000-8000-0000000000d0"), Assert.Single(outdated).PageId);
    }

    [Fact]
    public async Task MigrateAsync_KeepsExistingChaptersAsTheUsersAtTheFirstParagraph()
    {
        Directory.CreateDirectory(_storage.RootDirectory);
        await using (var connection = await OpenRawConnectionAsync())
        {
            await new SchemaMigrator(MigrationCatalog.All.Take(4).ToList()).MigrateAsync(connection, Ct);
            await QueryStringAsync(
                connection,
                """
                INSERT INTO books (id, title, status, created_at, updated_at) VALUES ('0190a000-0000-7000-8000-00000000000b', 'Old', 0, 0, 0);
                INSERT INTO captures (id, book_id, position, mode, captured_at) VALUES ('0190a000-0000-7000-8000-00000000000c', '0190a000-0000-7000-8000-00000000000b', 0, 1, 0);
                INSERT INTO pages (id, book_id, capture_id, side, processing_state, processing_error) VALUES
                    ('0190a000-0000-7000-8000-0000000000d0', '0190a000-0000-7000-8000-00000000000b', '0190a000-0000-7000-8000-00000000000c', 0, 2, NULL);
                INSERT INTO chapters (id, book_id, start_page_id, title) VALUES
                    ('0190a000-0000-7000-8000-0000000000a0', '0190a000-0000-7000-8000-00000000000b', '0190a000-0000-7000-8000-0000000000d0', 'Kept');
                """);
        }

        var bookId = Guid.Parse("0190a000-0000-7000-8000-00000000000b");
        var pageId = Guid.Parse("0190a000-0000-7000-8000-0000000000d0");
        var chapters = await _storage.Chapters.GetByBookAsync(bookId, Ct);

        Assert.Equal(
            new Chapter(Guid.Parse("0190a000-0000-7000-8000-0000000000a0"), bookId, "Kept", pageId, 0, ChapterSource.User),
            Assert.Single(chapters));

        // A second chapter may now start on the same page, at another paragraph.
        await _storage.Chapters.AddAsync(pageId, 2, "Second", cancellationToken: Ct);
        Assert.Equal(2, (await _storage.Chapters.GetByBookAsync(bookId, Ct)).Count);
    }

    [Fact]
    public async Task MigrateAsync_GivesEbooksExportedSinceTheContentVersionTheFirstRules()
    {
        Directory.CreateDirectory(_storage.RootDirectory);
        await using (var connection = await OpenRawConnectionAsync())
        {
            await new SchemaMigrator(MigrationCatalog.All.Take(10).ToList()).MigrateAsync(connection, Ct);
            await QueryStringAsync(
                connection,
                """
                INSERT INTO books (id, title, status, created_at, updated_at, content_version, exported_version) VALUES
                    ('0190a000-0000-7000-8000-00000000000b', 'Exported', 0, 0, 0, 3, 3),
                    ('0190a000-0000-7000-8000-00000000000e', 'Unknown', 0, 0, 0, 2, NULL);
                """);
        }

        var exported = await _storage.Versions.GetAsync(Guid.Parse("0190a000-0000-7000-8000-00000000000b"), Ct);
        var unknown = await _storage.Versions.GetAsync(Guid.Parse("0190a000-0000-7000-8000-00000000000e"), Ct);

        Assert.Equal(new BookVersions(3, 3, "content:1;epub:1;text:1"), exported);
        Assert.Equal(new BookVersions(2, null, null), unknown);
    }

    [Fact]
    public async Task MigrateAsync_RejectsDatabaseFromNewerAppVersion()
    {
        await _storage.Books.GetAllAsync(Ct);
        await using var connection = await OpenRawConnectionAsync();
        await QueryStringAsync(connection, "PRAGMA user_version = 99;");

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => new SchemaMigrator(MigrationCatalog.All).MigrateAsync(connection, Ct));
    }

    [Fact]
    public void Constructor_RejectsGapsInVersionNumbers()
    {
        Migration[] migrations = [new(1, "first", "SELECT 1;"), new(3, "third", "SELECT 1;")];

        Assert.Throws<ArgumentException>(() => new SchemaMigrator(migrations));
    }

    private async Task<SqliteConnection> OpenRawConnectionAsync()
    {
        var connection = new SqliteConnection($"Data Source={Path.Combine(_storage.RootDirectory, "bindery.db")}");
        await connection.OpenAsync(Ct);

        return connection;
    }

    private static async Task<string?> QueryStringAsync(SqliteConnection connection, string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;

        return (await command.ExecuteScalarAsync(Ct))?.ToString();
    }

    private static async Task<List<string>> QueryTableNamesAsync(SqliteConnection connection)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table' ORDER BY name;";
        await using var reader = await command.ExecuteReaderAsync(Ct);
        var names = new List<string>();

        while (await reader.ReadAsync(Ct))
        {
            names.Add(reader.GetString(0));
        }

        return names;
    }
}
