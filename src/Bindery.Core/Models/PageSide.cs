namespace Bindery.Core.Models;

/// <summary>
/// Which part of a capture a page is. The numeric order is the reading order within a capture.
/// Values are persisted – never renumber them.
/// </summary>
public enum PageSide
{
    /// <summary>The whole capture is one page.</summary>
    Single = 0,

    /// <summary>Left page of a double-page capture.</summary>
    Left = 1,

    /// <summary>Right page of a double-page capture.</summary>
    Right = 2,
}
