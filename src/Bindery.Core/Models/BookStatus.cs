namespace Bindery.Core.Models;

/// <summary>
/// Where a book is in the digitization workflow. Values are persisted – never renumber them.
/// </summary>
public enum BookStatus
{
    /// <summary>Pages are still being captured.</summary>
    Scanning = 0,

    /// <summary>Capturing is finished; pages are being processed.</summary>
    Processing = 1,

    /// <summary>All pages are processed; the book can be exported and read.</summary>
    Ready = 2,
}
