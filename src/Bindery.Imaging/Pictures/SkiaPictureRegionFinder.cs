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
/// paper has none.
/// </remarks>
internal sealed class SkiaPictureRegionFinder : IPictureRegionFinder
{
    /// <summary>Raise this whenever a change finds other pictures: pages searched with older rules are searched again.</summary>
    /// <remarks>1: pictures on text pages (#92).</remarks>
    public const int CurrentVersion = 1;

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

        return page.Groups()
            .Where(box => PictureRules.IsPicture(box, page))
            .Select(box => Region(box, page.Grid, ink))
            .OrderBy(region => region.Top)
            .ToList();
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
