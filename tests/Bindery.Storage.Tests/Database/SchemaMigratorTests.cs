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
            ["books", "capture_splits", "captures", "chapters", "page_texts", "pages"],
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
        Assert.Equal(2, await SchemaMigrator.GetVersionAsync(upgraded, Ct));
        Assert.Contains("capture_splits", await QueryTableNamesAsync(upgraded));
        Assert.Equal("Old", Assert.Single(books).Title);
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
