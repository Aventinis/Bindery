namespace Bindery.App.Features.Scan;

/// <summary>
/// Where a photo taken on the scan screen goes.
/// </summary>
public enum ScanTargetKind
{
    /// <summary>After the book's last capture.</summary>
    Append,

    /// <summary>At a position inside the book, e.g. for a forgotten page.</summary>
    Insert,

    /// <summary>In place of an existing capture.</summary>
    Replace,
}
