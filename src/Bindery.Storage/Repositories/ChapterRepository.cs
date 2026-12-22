using Bindery.Core.Models;
using Bindery.Core.Storage;
using Bindery.Storage.Database;
using Microsoft.Data.Sqlite;

namespace Bindery.Storage.Repositories;

/// <inheritdoc cref="IChapterRepository"/>
internal sealed class ChapterRepository(SqliteConnectionFactory connections) : IChapterRepository
{
    private const string Columns = "ch.id, ch.book_id, ch.title, ch.start_page_id";

    public async Task<Chapter> AddAsync(Guid startPageId, string title, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);

        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);

        var bookId = await GetBookIdOfPageAsync(connection, transaction, startPageId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Page), startPageId);
        await EnsureNoChapterStartsOnAsync(connection, transaction, startPageId, cancellationToken);

        var chapter = new Chapter(Guid.CreateVersion7(), bookId, title, startPageId);

        await using var command = connection
            .CreateCommand(
                "INSERT INTO chapters (id, book_id, title, start_page_id) VALUES ($id, $book, $title, $page);",
                transaction)
            .WithParameter("$id", SqliteValues.FromGuid(chapter.Id))
            .WithParameter("$book", SqliteValues.FromGuid(chapter.BookId))
            .WithParameter("$title", chapter.Title)
            .WithParameter("$page", SqliteValues.FromGuid(chapter.StartPageId));

        await command.ExecuteNonQueryAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return chapter;
    }

    public async Task<IReadOnlyList<Chapter>> GetByBookAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = connection
            .CreateCommand(
                $"""
                SELECT {Columns}
                FROM chapters ch
                JOIN pages p ON p.id = ch.start_page_id
                JOIN captures c ON c.id = p.capture_id
                WHERE ch.book_id = $book
                ORDER BY c.position, p.side;
                """)
            .WithParameter("$book", SqliteValues.FromGuid(bookId));

        return await command.ReadAllAsync(Map, cancellationToken);
    }

    public async Task<Chapter> RenameAsync(Guid chapterId, string title, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);

        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = connection
            .CreateCommand("UPDATE chapters SET title = $title WHERE id = $id RETURNING id, book_id, title, start_page_id;")
            .WithParameter("$id", SqliteValues.FromGuid(chapterId))
            .WithParameter("$title", title);

        return await command.ReadSingleOrDefaultAsync(Map, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Chapter), chapterId);
    }

    public async Task<bool> DeleteAsync(Guid chapterId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = connection
            .CreateCommand("DELETE FROM chapters WHERE id = $id;")
            .WithParameter("$id", SqliteValues.FromGuid(chapterId));

        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    private static async Task<Guid?> GetBookIdOfPageAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        Guid pageId,
        CancellationToken cancellationToken)
    {
        await using var command = connection
            .CreateCommand("SELECT book_id FROM pages WHERE id = $page;", transaction)
            .WithParameter("$page", SqliteValues.FromGuid(pageId));
        var bookIds = await command.ReadAllAsync(reader => reader.GetGuidValue(0), cancellationToken);

        return bookIds.Count == 0 ? null : bookIds[0];
    }

    private static async Task EnsureNoChapterStartsOnAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        Guid pageId,
        CancellationToken cancellationToken)
    {
        await using var command = connection
            .CreateCommand("SELECT COUNT(*) FROM chapters WHERE start_page_id = $page;", transaction)
            .WithParameter("$page", SqliteValues.FromGuid(pageId));

        if (await command.ExecuteInt64Async(cancellationToken) > 0)
        {
            throw new InvalidOperationException($"A chapter already starts on page '{pageId}'.");
        }
    }

    private static Chapter Map(SqliteDataReader reader)
    {
        return new Chapter(
            reader.GetGuidValue(0),
            reader.GetGuidValue(1),
            reader.GetString(2),
            reader.GetGuidValue(3));
    }
}
