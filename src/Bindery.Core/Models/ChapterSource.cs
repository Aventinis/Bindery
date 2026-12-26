namespace Bindery.Core.Models;

/// <summary>
/// Who decided a chapter. A suggestion is replaced whenever the chapters are suggested again; a chapter the user
/// added or renamed never is. Values are persisted – never renumber them.
/// </summary>
public enum ChapterSource
{
    /// <summary>Suggested from the book text.</summary>
    Suggested = 0,

    /// <summary>Added or renamed by the user.</summary>
    User = 1,
}
