using Bindery.Core.Imaging;
using Bindery.Core.Ocr;
using Bindery.Imaging.Analysis;
using Bindery.Imaging.Decoding;

namespace Bindery.Imaging.Pictures;

/// <inheritdoc cref="IPictureRegionFinder"/>
/// <remarks>
/// Works on a small copy of the page: <see cref="InkMask"/> marks the print, <see cref="PicturePage"/> divides it
/// into cells of half a line, leaves out the recognized lines and the paper's edge and joins the ink that remains
/// (<see cref="CellGroups"/>), and <see cref="PictureRules"/> keeps the groups that are pictures. A page without bright
/// paper has none. A region ends where a recognized line reaches into it across its top or bottom edge, so the text
/// around a picture stays out of it – out of its image and in the book text.
/// </remarks>
internal sealed class SkiaPictureRegionFinder : IPictureRegionFinder
{
    /// <summary>Raise this whenever a change finds other pictures: pages searched with older rules are searched again.</summary>
    /// <remarks>
    /// 1: pictures on text pages (#92). 2: regions end at the lines that reach into them, pages without bright paper
    /// have none (#92).
    /// </remarks>
    public const int CurrentVersion = 2;

    /// <summary>The page is analysed at most this large; enough to tell a drawing from blank paper.</summary>
    internal const int AnalysisMaxEdge = 1000;

    public int Version => CurrentVersion;

    public Task<IReadOnlyList<PictureRegion>> FindAsync(
        string imagePath,
        OcrResult layout,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(imagePath);
        ArgumentNullException.ThrowIfNull(layout);

        // Decoding and analysis are CPU-bound; keep them off the caller's thread.
        return Task.Run(() => Find(imagePath, layout, cancellationToken), cancellationToken);
    }

    internal static IReadOnlyList<PictureRegion> Find(string imagePath, OcrResult layout, CancellationToken cancellationToken)
    {
        using var bitmap = ImageDecoder.DecodeUpright(imagePath, AnalysisMaxEdge, cancellationToken);
        var image = LuminanceImage.FromBitmap(bitmap);
        cancellationToken.ThrowIfCancellationRequested();

        return Find(image, layout);
    }

    internal static IReadOnlyList<PictureRegion> Find(LuminanceImage image, OcrResult layout)
    {
        if (!PictureRules.HasPaper(image))
        {
            return [];
        }

        var ink = InkMask.Create(image);
        var page = PicturePage.Create(ink, layout);

        var lines = layout.Blocks.SelectMany(block => block.Lines).ToList();

        return page.Groups()
            .Where(box => PictureRules.IsPicture(box, page))
            .Select(box => Region(box, page.Grid, ink))
            .Select(region => WithoutLinesAtItsEdges(region, lines, layout))
            .Where(region => region.Height > 0)
            .OrderBy(region => region.Top)
            .ToList();
    }

    /// <summary>
    /// The region with its top moved below and its bottom moved above every line that crosses them: the cells hold
    /// half a line, so a region may reach into the line above or below the picture.
    /// </summary>
    private static PictureRegion WithoutLinesAtItsEdges(PictureRegion region, List<OcrLine> lines, OcrResult layout)
    {
        var top = region.Top;
        var bottom = region.Bottom;

        foreach (var line in lines)
        {
            var left = (double)line.Bounds.Left / layout.ImageWidth;
            var right = (double)line.Bounds.Right / layout.ImageWidth;
            var lineTop = (double)line.Bounds.Top / layout.ImageHeight;
            var lineBottom = (double)line.Bounds.Bottom / layout.ImageHeight;

            if (right <= region.Left || left >= region.Right)
            {
                continue;
            }

            if (lineTop < region.Top && lineBottom > top)
            {
                top = lineBottom;
            }

            if (lineBottom > region.Bottom && lineTop < bottom)
            {
                bottom = lineTop;
            }
        }

        return region with { Top = top, Height = Math.Max(0, bottom - top) };
    }

    private static PictureRegion Region(CellBox box, PictureGrid grid, InkMask ink)
    {
        var left = (double)box.Left * grid.CellSize / ink.Width;
        var top = (double)box.Top * grid.CellSize / ink.Height;
        var right = Math.Min(1, (double)(box.Right + 1) * grid.CellSize / ink.Width);
        var bottom = Math.Min(1, (double)(box.Bottom + 1) * grid.CellSize / ink.Height);

        return new PictureRegion(left, top, right - left, bottom - top);
    }
}
