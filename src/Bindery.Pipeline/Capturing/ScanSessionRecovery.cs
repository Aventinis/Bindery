using Bindery.Core.Scanning;
using Bindery.Core.Storage;

namespace Bindery.Pipeline.Capturing;

/// <inheritdoc cref="IScanSessionRecovery"/>
internal sealed class ScanSessionRecovery(
    IScanSessionStore store,
    IBookRepository books,
    ICaptureRepository captures,
    TimeProvider timeProvider) : IScanSessionRecovery
{
    /// <summary>How old an interrupted session may be and still be offered.</summary>
    public static readonly TimeSpan MaxAge = TimeSpan.FromDays(1);

    private readonly Lock _lock = new();
    private bool _taken;

    public void Remember(Guid bookId, int? insertPosition)
    {
        if (insertPosition is { } position)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(position, nameof(insertPosition));
        }

        store.Save(new ScanSession(bookId, insertPosition, timeProvider.GetUtcNow()));
    }

    public void Forget()
    {
        store.Clear();
    }

    public async Task<InterruptedScanSession?> TakeInterruptedAsync(CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            if (_taken)
            {
                return null;
            }

            _taken = true;
        }

        var session = store.Load();

        // Offered once: the scan screen remembers the session again if the user goes back to it.
        store.Clear();

        if (session is null || timeProvider.GetUtcNow() - session.LastActive > MaxAge)
        {
            return null;
        }

        var book = await books.GetAsync(session.BookId, cancellationToken);

        if (book is null)
        {
            return null;
        }

        return new InterruptedScanSession(book.Id, book.Title, await ClampAsync(session, cancellationToken));
    }

    /// <summary>Photos may have been deleted since; the insert position stays within the book's captures.</summary>
    private async Task<int?> ClampAsync(ScanSession session, CancellationToken cancellationToken)
    {
        if (session.InsertPosition is not { } position)
        {
            return null;
        }

        var count = (await captures.GetByBookAsync(session.BookId, cancellationToken)).Count;

        return Math.Min(position, count);
    }
}
