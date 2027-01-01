using Bindery.Core.Models;
using Bindery.Core.Storage;
using Bindery.Storage.Database;
using Microsoft.Data.Sqlite;

namespace Bindery.Storage.Repositories;

/// <inheritdoc cref="IBookVersionRepository"/>
/// <remarks>The content version is raised by the triggers of <see cref="Database.Migrations.Migration010ContentVersion"/>.</remarks>
internal sealed class BookVersionRepository(SqliteConnectionFactory connections) : IBookVersionRepository
{
    public async Task<BookVersions?> GetAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = connection
            .CreateCommand("SELECT content_version, exported_version FROM books WHERE id = $book;")
            .WithParameter("$book", SqliteValues.FromGuid(bookId));

        return await command.ReadSingleOrDefaultAsync(Map, cancellationToken);
    }

    public async Task MarkExportedAsync(Guid bookId, long contentVersion, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(contentVersion);

        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = connection
            .CreateCommand("UPDATE books SET exported_version = $version WHERE id = $book;")
            .WithParameter("$book", SqliteValues.FromGuid(bookId))
            .WithParameter("$version", contentVersion);

        if (await command.ExecuteNonQueryAsync(cancellationToken) == 0)
        {
            throw new EntityNotFoundException(nameof(Book), bookId);
        }
    }

    private static BookVersions Map(SqliteDataReader reader)
    {
        return new BookVersions(reader.GetInt64(0), reader.IsDBNull(1) ? null : reader.GetInt64(1));
    }
}
