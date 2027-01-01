namespace Bindery.Core.Models;

/// <summary>
/// Where a picture on a text page comes from. Values are persisted – never renumber them.
/// </summary>
public enum PictureSource
{
    /// <summary>Found on the page by processing (#92); replaced when the page is searched again.</summary>
    Suggested = 0,

    /// <summary>Marked by the user; never replaced.</summary>
    User = 1,
}
