using Bindery.Core.Scanning;

namespace Bindery.App.Services;

/// <summary>
/// Keeps the open scan session in the app's preferences (SharedPreferences on Android), which survive the process.
/// </summary>
public sealed class PreferencesScanSessionStore(IPreferences preferences) : IScanSessionStore
{
    private const string BookIdKey = "scan_session_book";
    private const string InsertPositionKey = "scan_session_insert_at";
    private const string LastActiveKey = "scan_session_last_active";

    /// <summary>Stored for a session that appends its photos.</summary>
    private const int NoInsertPosition = -1;

    public void Save(ScanSession session)
    {
        ArgumentNullException.ThrowIfNull(session);

        preferences.Set(BookIdKey, session.BookId.ToString("D"));
        preferences.Set(InsertPositionKey, session.InsertPosition ?? NoInsertPosition);
        preferences.Set(LastActiveKey, session.LastActive.ToUnixTimeMilliseconds());
    }

    public ScanSession? Load()
    {
        if (!Guid.TryParse(preferences.Get(BookIdKey, string.Empty), out var bookId))
        {
            return null;
        }

        var insertPosition = preferences.Get(InsertPositionKey, NoInsertPosition);
        var lastActive = DateTimeOffset.FromUnixTimeMilliseconds(preferences.Get(LastActiveKey, 0L));

        return new ScanSession(bookId, insertPosition >= 0 ? insertPosition : null, lastActive);
    }

    public void Clear()
    {
        preferences.Remove(BookIdKey);
        preferences.Remove(InsertPositionKey);
        preferences.Remove(LastActiveKey);
    }
}
