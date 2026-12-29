namespace Bindery.Core.Models;

/// <summary>
/// Who chose a page's role. A suggestion is replaced by the next recognition; a choice of the user never is.
/// Values are persisted – never renumber them.
/// </summary>
public enum PageRoleSource
{
    /// <summary>Suggested from the recognized layout (or the default <see cref="PageRole.Text"/>).</summary>
    Suggested = 0,

    /// <summary>Chosen by the user.</summary>
    User = 1,
}
