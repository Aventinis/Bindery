using Bindery.Core.Models;
using Bindery.Core.Storage;
using Bindery.Core.Text;
using Bindery.Storage.Database;
using Microsoft.Data.Sqlite;

namespace Bindery.Storage.Repositories;

/// <inheritdoc cref="IChapterRepository"/>
internal sealed class ChapterRepository(SqliteConnectionFactory connections) : IChapterRepository
{
    private const string Columns = "ch.id, ch.book_id, ch.title, ch.start_page_id, ch.start_paragraph, ch.source";

    public async Task<Chapter> AddAsync(
        Guid startPageId,
        int startParagraph,
        string title,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(startParagraph);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);

        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);

        var bookId = await GetBookIdOfPageAsync(connection, transaction, startPageId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Page), startPageId);
        var existing = await GetAtAsync(connection, transaction, startPageId, startParagraph, cancellationToken);

        if (existing?.Source == ChapterSource.User)
        {
            throw new InvalidOperationException(
                $"A chapter already starts at paragraph {startParagraph} of page '{startPageId}'.");
        }

        if (existing is not null)
        {
            await DeleteRowAsync(connection, transaction, existing.Id, cancellationToken);
        }

        await ForgetDismissalAsync(connection, transaction, startPageId, startParagraph, cancellationToken);

        var chapter = new Chapter(Guid.CreateVersion7(), bookId, title, startPageId, startParagraph, ChapterSource.User);
        await InsertAsync(connection, transaction, chapter, cancellationToken);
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
                ORDER BY c.position, p.side, ch.start_paragraph;
                """)
            .WithParameter("$book", SqliteValues.FromGuid(bookId));

        return await command.ReadAllAsync(Map, cancellationToken);
    }

    public async Task<Chapter> RenameAsync(Guid chapterId, string title, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);

        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = connection
            .CreateCommand(
                """
                UPDATE chapters SET title = $title, source = $user WHERE id = $id
                RETURNING id, book_id, title, start_page_id, start_paragraph, source;
                """)
            .WithParameter("$id", SqliteValues.FromGuid(chapterId))
            .WithParameter("$title", title)
            .WithParameter("$user", SqliteValues.FromEnum(ChapterSource.User));

        return await command.ReadSingleOrDefaultAsync(Map, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Chapter), chapterId);
    }

    public async Task<bool> DeleteAsync(Guid chapterId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        await using var dismiss = connection
            .CreateCommand(
                """
                INSERT OR IGNORE INTO chapter_dismissals (page_id, paragraph)
                SELECT start_page_id, start_paragraph FROM chapters WHERE id = $id;
                """,
                transaction)
            .WithParameter("$id", SqliteValues.FromGuid(chapterId));

        await dismiss.ExecuteNonQueryAsync(cancellationToken);
        var deleted = await DeleteRowAsync(connection, transaction, chapterId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return deleted;
    }

    public async Task ReplaceSuggestionsAsync(
        Guid bookId,
        IReadOnlyList<ChapterSuggestion> suggestions,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(suggestions);

        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        await using var delete = connection
            .CreateCommand("DELETE FROM chapters WHERE book_id = $book AND source = $suggested;", transaction)
            .WithParameter("$book", SqliteValues.FromGuid(bookId))
            .WithParameter("$suggested", SqliteValues.FromEnum(ChapterSource.Suggested));

        await delete.ExecuteNonQueryAsync(cancellationToken);

        foreach (var suggestion in suggestions)
        {
            await InsertSuggestionAsync(connection, transaction, bookId, suggestion, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    /// <summary>
    /// Inserts a suggestion unless its page is not in the book, a chapter already starts there (one of the user,
    /// or an earlier suggestion of the same list) or the user dismissed that start.
    /// </summary>
    private static async Task InsertSuggestionAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        Guid bookId,
        ChapterSuggestion suggestion,
        CancellationToken cancellationToken)
    {
        if (suggestion.Paragraph < 0 || string.IsNullOrWhiteSpace(suggestion.Title))
        {
            return;
        }

        await using var command = connection
            .CreateCommand(
                """
                INSERT INTO chapters (id, book_id, start_page_id, start_paragraph, title, source)
                SELECT $id, $book, $page, $paragraph, $title, $suggested
                WHERE EXISTS (SELECT 1 FROM pages WHERE id = $page AND book_id = $book)
                  AND NOT EXISTS (SELECT 1 FROM chapter_dismissals WHERE page_id = $page AND paragraph = $paragraph)
                ON CONFLICT (start_page_id, start_paragraph) DO NOTHING;
                """,
                transaction)
            .WithParameter("$id", SqliteValues.FromGuid(Guid.CreateVersion7()))
            .WithParameter("$book", SqliteValues.FromGuid(bookId))
            .WithParameter("$page", SqliteValues.FromGuid(suggestion.PageId))
            .WithParameter("$paragraph", suggestion.Paragraph)
            .WithParameter("$title", suggestion.Title)
            .WithParameter("$suggested", SqliteValues.FromEnum(ChapterSource.Suggested));

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task InsertAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        Chapter chapter,
        CancellationToken cancellationToken)
    {
        await using var command = connection
            .CreateCommand(
                """
                INSERT INTO chapters (id, book_id, start_page_id, start_paragraph, title, source)
                VALUES ($id, $book, $page, $paragraph, $title, $source);
                """,
                transaction)
            .WithParameter("$id", SqliteValues.FromGuid(chapter.Id))
            .WithParameter("$book", SqliteValues.FromGuid(chapter.BookId))
            .WithParameter("$page", SqliteValues.FromGuid(chapter.StartPageId))
            .WithParameter("$paragraph", chapter.StartParagraph)
            .WithParameter("$title", chapter.Title)
            .WithParameter("$source", SqliteValues.FromEnum(chapter.Source));

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task<Chapter?> GetAtAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        Guid pageId,
        int paragraph,
        CancellationToken cancellationToken)
    {
        await using var command = connection
            .CreateCommand(
                $"SELECT {Columns} FROM chapters ch WHERE ch.start_page_id = $page AND ch.start_paragraph = $paragraph;",
                transaction)
            .WithParameter("$page", SqliteValues.FromGuid(pageId))
            .WithParameter("$paragraph", paragraph);

        return await command.ReadSingleOrDefaultAsync(Map, cancellationToken);
    }

    private static async Task<bool> DeleteRowAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        Guid chapterId,
        CancellationToken cancellationToken)
    {
        await using var command = connection
            .CreateCommand("DELETE FROM chapters WHERE id = $id;", transaction)
            .WithParameter("$id", SqliteValues.FromGuid(chapterId));

        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    private static async Task ForgetDismissalAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        Guid pageId,
        int paragraph,
        CancellationToken cancellationToken)
    {
        await using var command = connection
            .CreateCommand("DELETE FROM chapter_dismissals WHERE page_id = $page AND paragraph = $paragraph;", transaction)
            .WithParameter("$page", SqliteValues.FromGuid(pageId))
            .WithParameter("$paragraph", paragraph);

        await command.ExecuteNonQueryAsync(cancellationToken);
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

    private static Chapter Map(SqliteDataReader reader)
    {
        return new Chapter(
            reader.GetGuidValue(0),
            reader.GetGuidValue(1),
            reader.GetString(2),
            reader.GetGuidValue(3),
            reader.GetInt32(4),
            (ChapterSource)reader.GetInt32(5));
    }
}
