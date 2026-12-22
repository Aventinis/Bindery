using Bindery.Storage.Database;
using Microsoft.Data.Sqlite;

namespace Bindery.Storage.Maintenance;

/// <summary>
/// Ids of all books, captures and pages in the database, used to find files no row refers to.
/// </summary>
internal sealed class KnownIds
{
    private KnownIds(HashSet<Guid> books, HashSet<Guid> captures, HashSet<Guid> pages)
    {
        Books = books;
        Captures = captures;
        Pages = pages;
    }

    public HashSet<Guid> Books { get; }

    public HashSet<Guid> Captures { get; }

    public HashSet<Guid> Pages { get; }

    /// <summary>Previews are named after the capture or page they show.</summary>
    public bool IsCaptureOrPage(Guid id)
    {
        return Captures.Contains(id) || Pages.Contains(id);
    }

    public static async Task<KnownIds> LoadAsync(SqliteConnectionFactory connections, CancellationToken cancellationToken)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);

        var books = await ReadIdsAsync(connection, "SELECT id FROM books;", cancellationToken);
        var captures = await ReadIdsAsync(connection, "SELECT id FROM captures;", cancellationToken);
        var pages = await ReadIdsAsync(connection, "SELECT id FROM pages;", cancellationToken);

        return new KnownIds(books, captures, pages);
    }

    private static async Task<HashSet<Guid>> ReadIdsAsync(
        SqliteConnection connection,
        string sql,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand(sql);
        var ids = await command.ReadAllAsync(reader => reader.GetGuidValue(0), cancellationToken);

        return [.. ids];
    }
}
