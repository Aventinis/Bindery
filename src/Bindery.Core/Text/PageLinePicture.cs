namespace Bindery.Core.Text;

/// <summary>
/// Where a picture that shares its page with text (#92) sits among the page's lines.
/// </summary>
/// <param name="PictureId">The picture (<c>PagePicture.Id</c>).</param>
/// <param name="LineIndex">
/// The first line of <see cref="PageLines.Lines"/> that lies below the picture's top; the number of lines for a
/// picture below all of them.
/// </param>
public sealed record PageLinePicture(Guid PictureId, int LineIndex);
