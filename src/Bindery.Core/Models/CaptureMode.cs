namespace Bindery.Core.Models;

/// <summary>
/// What a capture shows. Values are persisted – never renumber them.
/// </summary>
public enum CaptureMode
{
    /// <summary>An open book with a left and a right page.</summary>
    DoublePage = 0,

    /// <summary>A single page, e.g. the cover or the back cover.</summary>
    SinglePage = 1,
}
