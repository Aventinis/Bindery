namespace Bindery.Core.Scanning;

/// <summary>
/// Offers the scan screen again after the app was ended while it was open (#27): the screen remembers its session
/// while it is open and forgets it when the user leaves it, so a session still remembered at the next start was
/// interrupted.
/// </summary>
public interface IScanSessionRecovery
{
    /// <summary>Remembers that the scan screen of <paramref name="bookId"/> is open.</summary>
    /// <param name="bookId">The book being photographed.</param>
    /// <param name="insertPosition">Where the next photo is inserted; <see langword="null"/> when photos are appended.</param>
    void Remember(Guid bookId, int? insertPosition);

    /// <summary>Forgets the session: the user left the scan screen.</summary>
    void Forget();

    /// <summary>
    /// Returns the interrupted session once per app start and forgets it. Returns <see langword="null"/> if there is
    /// none, it was already taken, its book no longer exists or it is older than a day: after that the question
    /// would come as a surprise.
    /// </summary>
    Task<InterruptedScanSession?> TakeInterruptedAsync(CancellationToken cancellationToken = default);
}
