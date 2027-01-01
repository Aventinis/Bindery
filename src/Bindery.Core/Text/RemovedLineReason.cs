namespace Bindery.Core.Text;

/// <summary>
/// Why the text post-processing left a line out of the book text. Not persisted.
/// </summary>
public enum RemovedLineReason
{
    /// <summary>A printed page number.</summary>
    PageNumber = 0,

    /// <summary>A line at the top that recurs on other pages, such as the book or chapter title.</summary>
    RunningHeader = 1,

    /// <summary>A line at the bottom that recurs on other pages.</summary>
    RunningFooter = 2,

    /// <summary>A label within a picture on a text page (#92), such as a place on a map.</summary>
    Picture = 3,
}
