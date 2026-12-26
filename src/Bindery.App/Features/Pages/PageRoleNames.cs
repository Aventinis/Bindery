using Bindery.App.Resources.Strings;
using Bindery.Core.Models;
using Page = Bindery.Core.Models.Page;

namespace Bindery.App.Features.Pages;

/// <summary>
/// Names of page roles for the role menu and the short badge on a capture in the page overview.
/// </summary>
public static class PageRoleNames
{
    /// <summary>The roles in the order the menu offers them.</summary>
    public static IReadOnlyList<PageRole> All { get; } = [PageRole.Text, PageRole.Illustration, PageRole.Contents, PageRole.Skip];

    /// <summary>The name of a role in the role menu.</summary>
    public static string Name(PageRole role)
    {
        return role switch
        {
            PageRole.Illustration => AppResources.PageRoleIllustration,
            PageRole.Contents => AppResources.PageRoleContents,
            PageRole.Skip => AppResources.PageRoleSkip,
            _ => AppResources.PageRoleText,
        };
    }

    /// <summary>
    /// The badge of a capture: the roles of its pages from left to right, or <see langword="null"/> if all of
    /// them are text.
    /// </summary>
    public static string? Badge(IEnumerable<Page> pagesOfCapture)
    {
        ArgumentNullException.ThrowIfNull(pagesOfCapture);

        var roles = pagesOfCapture.OrderBy(page => page.Side).Select(page => page.Role).ToList();

        return roles.All(role => role.IsBookText()) ? null : string.Join(" | ", roles.Select(ShortName));
    }

    private static string ShortName(PageRole role)
    {
        return role switch
        {
            PageRole.Illustration => AppResources.PageRoleBadgeIllustration,
            PageRole.Contents => AppResources.PageRoleBadgeContents,
            PageRole.Skip => AppResources.PageRoleBadgeSkip,
            _ => AppResources.PageRoleBadgeText,
        };
    }
}
