namespace Bindery.Core.Scanning;

/// <summary>
/// Keeps the open scan session across app ends; implemented by the platform (e.g. the app's preferences).
/// </summary>
public interface IScanSessionStore
{
    /// <summary>Replaces the stored session.</summary>
    void Save(ScanSession session);

    /// <summary>Returns the stored session, or <see langword="null"/> if there is none.</summary>
    ScanSession? Load();

    /// <summary>Removes the stored session.</summary>
    void Clear();
}
