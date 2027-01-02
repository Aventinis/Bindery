using Bindery.Core.Models;
using Bindery.Core.Storage;

namespace Bindery.Pipeline.Pictures;

/// <inheritdoc cref="IPictureSpreadFinder"/>
/// <remarks>
/// Two pictures are one across the double page when they are on the left and the right page of the same capture,
/// both reach the fold and overlap in height over a good part of the taller one. The height is a loose cue only: each
/// page is cropped and straightened on its own and a half may reach higher than the other (text above one half), but
/// a small picture beside a full-page one – two pictures that both touch the fold – overlaps too little. Dismissed
/// pictures take no part, nor do pages the book does not show as text or picture (contents, skipped). Text pages and
/// illustration pages pair alike (#103): a map across a double page is found on its illustration pages the same way.
/// The rule works on what is stored, so it needs no search of its own.
/// </remarks>
internal sealed class PictureSpreadFinder(IPageRepository pages, IPagePictureRepository pictures) : IPictureSpreadFinder
{
    /// <summary>How close to the fold a half must reach, as a share of its page's width from the outer edge.</summary>
    internal const double FoldReach = 0.88;

    /// <summary>The least shared height, as a share of the taller half's height.</summary>
    internal const double MinOverlap = 0.4;

    public async Task<IReadOnlyList<PictureSpread>> FindAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        var bookPictures = await pictures.GetForBookAsync(bookId, cancellationToken);

        if (bookPictures.Count < 2)
        {
            return [];
        }

        var bookPages = await pages.GetByBookAsync(bookId, cancellationToken);

        return Pair(bookPages, bookPictures);
    }

    /// <summary>Pairs the pictures of <paramref name="bookPictures"/> that run across a double page.</summary>
    internal static IReadOnlyList<PictureSpread> Pair(IReadOnlyList<Page> bookPages, IReadOnlyList<PagePicture> bookPictures)
    {
        var shown = bookPictures.Where(picture => !picture.IsDismissed).ToLookup(picture => picture.PageId);
        var spreads = new List<PictureSpread>();

        foreach (var capture in bookPages.Where(IsShown).GroupBy(page => page.CaptureId))
        {
            var left = capture.FirstOrDefault(page => page.Side == PageSide.Left);
            var right = capture.FirstOrDefault(page => page.Side == PageSide.Right);

            if (left is not null && right is not null)
            {
                spreads.AddRange(PairOnCapture([.. shown[left.Id]], [.. shown[right.Id]]));
            }
        }

        return spreads;
    }

    /// <summary>Whether the book shows the page: as text or as an illustration page.</summary>
    private static bool IsShown(Page page)
    {
        return page.Role is PageRole.Text or PageRole.Illustration;
    }

    /// <summary>The best pairs of one double page: the largest overlap first, each picture used once.</summary>
    private static IEnumerable<PictureSpread> PairOnCapture(List<PagePicture> left, List<PagePicture> right)
    {
        var used = new HashSet<Guid>();

        foreach (var (spread, _) in Candidates(left, right).OrderByDescending(candidate => candidate.Overlap))
        {
            if (!used.Contains(spread.Left.Id) && !used.Contains(spread.Right.Id))
            {
                used.Add(spread.Left.Id);
                used.Add(spread.Right.Id);

                yield return spread;
            }
        }
    }

    /// <summary>Every pair of halves that reach the fold and overlap enough, with their overlap.</summary>
    private static List<(PictureSpread Spread, double Overlap)> Candidates(List<PagePicture> left, List<PagePicture> right)
    {
        var candidates = new List<(PictureSpread Spread, double Overlap)>();

        foreach (var leftHalf in left.Where(ReachesTheFoldFromTheLeft))
        {
            foreach (var rightHalf in right.Where(ReachesTheFoldFromTheRight))
            {
                var spread = new PictureSpread(leftHalf, rightHalf);
                var overlap = Overlap(spread);

                if (overlap >= MinOverlap)
                {
                    candidates.Add((spread, overlap));
                }
            }
        }

        return candidates;
    }

    private static bool ReachesTheFoldFromTheLeft(PagePicture picture)
    {
        return picture.Region.Right >= FoldReach;
    }

    private static bool ReachesTheFoldFromTheRight(PagePicture picture)
    {
        return picture.Region.Left <= 1 - FoldReach;
    }

    /// <summary>The height both halves share, as a share of the taller one's height.</summary>
    private static double Overlap(PictureSpread spread)
    {
        var left = spread.Left.Region;
        var right = spread.Right.Region;
        var shared = Math.Min(left.Bottom, right.Bottom) - Math.Max(left.Top, right.Top);
        var taller = Math.Max(left.Height, right.Height);

        return taller > 0 ? Math.Max(0, shared) / taller : 0;
    }
}
