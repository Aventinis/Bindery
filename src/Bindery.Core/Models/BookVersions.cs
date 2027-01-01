namespace Bindery.Core.Models;

/// <summary>
/// How far a book's content has changed, and at which point its e-book was last made.
/// </summary>
/// <param name="ContentVersion">
/// A counter that rises whenever something the e-book is made of changes: metadata and cover, photos and their split
/// lines, pages and their roles, page texts and layouts, the user's chapters and dismissed chapter starts.
/// </param>
/// <param name="ExportedVersion">
/// The <paramref name="ContentVersion"/> the last export started from, or <see langword="null"/> if it is not known
/// (never exported, or exported by an app version that did not record it).
/// </param>
public sealed record BookVersions(long ContentVersion, long? ExportedVersion)
{
    /// <summary>Whether the last export was made from the current content.</summary>
    public bool IsExportCurrent => ExportedVersion == ContentVersion;
}
