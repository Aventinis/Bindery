using Bindery.Core.Imaging;

namespace Bindery.Core.Models;

/// <summary>
/// A picture on a text page (#92): the e-book shows it at its place in the text, and the lines read into it are
/// left out of the running text.
/// </summary>
/// <param name="Id">The picture's id.</param>
/// <param name="PageId">The page it is on.</param>
/// <param name="Region">Where it is on the prepared page.</param>
/// <param name="Source">Found by processing or marked by the user.</param>
/// <param name="IsDismissed">Whether the user removed it: the page then reads as if it had no picture there.</param>
public sealed record PagePicture(Guid Id, Guid PageId, PictureRegion Region, PictureSource Source, bool IsDismissed = false);
