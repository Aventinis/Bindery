namespace Bindery.Core.Imaging;

/// <summary>
/// Which picture across a double page (#102) to cut from which photo: one half on each page, each found on its own
/// prepared page.
/// </summary>
/// <param name="ImagePath">The photo (capture image) of the double page.</param>
/// <param name="SplitX">The split line between the pages as a fraction of the upright photo's width.</param>
/// <param name="LeftRegion">The half on the left page, in fractions of the prepared left page.</param>
/// <param name="RightRegion">The half on the right page, in fractions of the prepared right page.</param>
/// <param name="Options">
/// How the pages are prepared and the picture is written; <see cref="PagePreparationOptions.MaxLongEdge"/> applies to
/// the whole picture and <see cref="PagePreparationOptions.Region"/> is ignored.
/// </param>
public sealed record SpreadPictureRequest(
    string ImagePath,
    double SplitX,
    PictureRegion LeftRegion,
    PictureRegion RightRegion,
    PagePreparationOptions Options);
