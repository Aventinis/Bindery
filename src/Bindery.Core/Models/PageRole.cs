namespace Bindery.Core.Models;

/// <summary>
/// What a page contributes to the book. Only <see cref="Text"/> pages make up the book text; see
/// <see cref="PageRoleExtensions.IsBookText"/>. Values are persisted – never renumber them.
/// </summary>
public enum PageRole
{
    /// <summary>Book text – the default for every page, including title pages, dedications and blank pages.</summary>
    Text = 0,

    /// <summary>A picture such as a map; its recognized labels are not book text.</summary>
    Illustration = 1,

    /// <summary>The printed table of contents; the e-book's own navigation replaces it.</summary>
    Contents = 2,

    /// <summary>Left out on purpose by the user, e.g. advertising pages or a page captured twice.</summary>
    Skip = 3,
}
