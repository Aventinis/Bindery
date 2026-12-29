namespace Bindery.Core.Models;

/// <summary>
/// The one place that decides which pages make up the book text – text post-processing, review and export
/// use it to leave out illustrations, the printed contents and skipped pages.
/// </summary>
public static class PageRoleExtensions
{
    /// <summary>Whether the text of a page with this role belongs to the book text.</summary>
    public static bool IsBookText(this PageRole role)
    {
        return role == PageRole.Text;
    }
}
