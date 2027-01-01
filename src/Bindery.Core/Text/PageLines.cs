namespace Bindery.Core.Text;

/// <summary>
/// The lines of one page in reading order: the compact input of the text post-processing. It holds no image
/// data and no word boxes, so the lines of a whole book fit into memory.
/// </summary>
/// <param name="PageId">The page the lines belong to.</param>
/// <param name="Lines">The lines in reading order; empty for a blank page.</param>
/// <param name="IsChecked">
/// Whether the user edited the page's text: the post-processing then arranges it, but repairs nothing in it that the
/// user may have meant (such as quotation marks).
/// </param>
public sealed record PageLines(Guid PageId, IReadOnlyList<TextLine> Lines, bool IsChecked = false);
