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
public sealed record PageLines(Guid PageId, IReadOnlyList<TextLine> Lines, bool IsChecked = false)
{
    /// <summary>The pictures that share the page with its text (#92), from top to bottom.</summary>
    public IReadOnlyList<PageLinePicture> Pictures { get; init; } = [];

    /// <summary>Lines of the page already left out of <see cref="Lines"/>, such as the labels within a picture.</summary>
    public IReadOnlyList<RemovedLine> RemovedLines { get; init; } = [];
}
