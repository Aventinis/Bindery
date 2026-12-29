using Bindery.Core.Models;

namespace Bindery.Core.Imaging;

/// <summary>
/// Which page to prepare from which photo.
/// </summary>
/// <param name="ImagePath">The photo (capture image) the page is cut from.</param>
/// <param name="Side">
/// <see cref="PageSide.Single"/> for the whole photo, <see cref="PageSide.Left"/> or <see cref="PageSide.Right"/>
/// for one half of a double page.
/// </param>
/// <param name="SplitX">
/// The split line as a fraction of the upright photo's width; required for <see cref="PageSide.Left"/> and
/// <see cref="PageSide.Right"/>, ignored for <see cref="PageSide.Single"/>.
/// </param>
/// <param name="Options">The preparation steps to apply.</param>
public sealed record PagePreparationRequest(
    string ImagePath,
    PageSide Side,
    double? SplitX,
    PagePreparationOptions Options);
