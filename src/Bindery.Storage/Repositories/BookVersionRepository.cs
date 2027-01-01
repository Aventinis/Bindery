using Bindery.Core.Models;
using Bindery.Core.Storage;
using Bindery.Storage.Database;
using Microsoft.Data.Sqlite;

namespace Bindery.Storage.Repositories;

/// <inheritdoc cref="IBookVersionRepository"/>
/// <remarks>
/// The content version is raised by the triggers of <see cref="Database.Migrations.Migration010ContentVersion"/>; the
/// rules an e-book was made with are stored since <see cref="Database.Migrations.Migration011EbookRules"/>.
/// </remarks>
internal sealed class BookVersionRepository(SqliteConnectionFactory connections) : IBookVersionRepository
{
    public async Task<BookVersions?> GetAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = connection
            .CreateCommand("SELECT content_version, exported_version, exported_rules FROM books WHERE id = $book;")
            .WithParameter("$book", SqliteValues.FromGuid(bookId));

        return await command.ReadSingleOrDefaultAsync(Map, cancellationToken);
    }

    public async Task MarkExportedAsync(Guid bookId, long contentVersion, string rules, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(contentVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(rules);

        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = connection
            .CreateCommand("UPDATE books SET exported_version = $version, exported_rules = $rules WHERE id = $book;")
            .WithParameter("$book", SqliteValues.FromGuid(bookId))
            .WithParameter("$version", contentVersion)
            .WithParameter("$rules", rules);

        if (await command.ExecuteNonQueryAsync(cancellationToken) == 0)
        {
            throw new EntityNotFoundException(nameof(Book), bookId);
        }
    }

    private static BookVersions Map(SqliteDataReader reader)
    {
        return new BookVersions(
            reader.GetInt64(0),
            reader.IsDBNull(1) ? null : reader.GetInt64(1),
            reader.IsDBNull(2) ? null : reader.GetString(2));
    }
}
