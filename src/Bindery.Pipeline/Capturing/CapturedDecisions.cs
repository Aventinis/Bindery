namespace Bindery.Pipeline.Capturing;

/// <summary>
/// What the user decided about the pages of one capture.
/// </summary>
/// <param name="BookId">The book of the capture.</param>
/// <param name="Pages">One entry per page that carries a decision.</param>
internal sealed record CapturedDecisions(Guid BookId, IReadOnlyList<PageDecisions> Pages)
{
    public bool IsEmpty => Pages.Count == 0;
}
