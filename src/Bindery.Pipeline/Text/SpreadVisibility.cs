using Bindery.Core.Text;
using Bindery.Pipeline.Pictures;

namespace Bindery.Pipeline.Text;

/// <summary>
/// Which halves of the pictures across a double page (#102, #103) the e-book leaves out: the right half of every
/// picture whose left half it shows – as a picture within a text page or as an illustration page –, so the picture is
/// shown once, at the place of its left page. A right half on an illustration page leaves out the whole page.
/// </summary>
/// <param name="Pictures">The pictures within text pages that are left out.</param>
/// <param name="Pages">The illustration pages that are left out.</param>
internal sealed record SpreadVisibility(IReadOnlySet<Guid> Pictures, IReadOnlySet<Guid> Pages)
{
    /// <summary>Nothing is left out.</summary>
    public static SpreadVisibility None { get; } = new(new HashSet<Guid>(), new HashSet<Guid>());

    /// <summary>
    /// Decides for <paramref name="spreads"/>, given the pictures <paramref name="text"/> places and the
    /// <paramref name="illustrationPages"/> that <paramref name="pageOrder"/> shows.
    /// </summary>
    public static SpreadVisibility Decide(
        IEnumerable<PictureSpread> spreads,
        BookText text,
        IReadOnlyList<Guid> pageOrder,
        IReadOnlySet<Guid> illustrationPages)
    {
        ArgumentNullException.ThrowIfNull(spreads);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(pageOrder);
        ArgumentNullException.ThrowIfNull(illustrationPages);

        var placed = text.Pictures.Select(picture => picture.PictureId).ToHashSet();
        var shownPages = pageOrder.Where(illustrationPages.Contains).ToHashSet();
        var pictures = new HashSet<Guid>();
        var pages = new HashSet<Guid>();

        foreach (var spread in spreads)
        {
            if (!placed.Contains(spread.Left.Id) && !shownPages.Contains(spread.Left.PageId))
            {
                continue;
            }

            pictures.Add(spread.Right.Id);

            if (shownPages.Contains(spread.Right.PageId))
            {
                pages.Add(spread.Right.PageId);
            }
        }

        return new SpreadVisibility(pictures, pages);
    }
}
