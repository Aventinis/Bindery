namespace Bindery.Core.Models;

/// <summary>
/// Origin of a page text. Values are persisted – never renumber them.
/// </summary>
public enum PageTextSource
{
    /// <summary>Produced by text recognition.</summary>
    Ocr = 0,

    /// <summary>Corrected or written by the user; must not be overwritten silently.</summary>
    UserEdited = 1,
}
