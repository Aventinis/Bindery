using Bindery.Core.Models;
using Page = Bindery.Core.Models.Page;

namespace Bindery.App.Features.Shared;

/// <summary>The pages of the book text whose recognized text is uncertain (<see cref="TextConfidence"/>).</summary>
public static class UncertainPages
{
    /// <summary>The uncertain pages among <paramref name="pages"/>, in their order.</summary>
    public static IReadOnlyList<Page> Find(IEnumerable<Page> pages, IReadOnlyDictionary<Guid, PageTextStatus> statuses)
    {
        ArgumentNullException.ThrowIfNull(pages);
        ArgumentNullException.ThrowIfNull(statuses);

        return pages.Where(page => IsUncertain(page, statuses)).ToList();
    }

    /// <summary>Whether a page of the book text has uncertain recognized text.</summary>
    public static bool IsUncertain(Page page, IReadOnlyDictionary<Guid, PageTextStatus> statuses)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(statuses);

        return page.Role.IsBookText() && statuses.TryGetValue(page.Id, out var status) && status.IsUncertain;
    }
}
