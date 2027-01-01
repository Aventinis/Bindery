namespace Bindery.Core.Text;

/// <summary>
/// A picture that shares its page with text (#92), placed in the book text where the reader reaches it: after the
/// last paragraph that begins above it. A paragraph that runs on past the picture stays whole.
/// </summary>
/// <param name="PictureId">The picture (<c>PagePicture.Id</c>).</param>
/// <param name="PageId">The page it is on.</param>
/// <param name="Position">
/// How many paragraphs of <see cref="BookText.Paragraphs"/> come before it; pictures with the same position keep
/// their order.
/// </param>
public sealed record BookPicture(Guid PictureId, Guid PageId, int Position);
