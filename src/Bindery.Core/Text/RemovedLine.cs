namespace Bindery.Core.Text;

/// <summary>
/// A line the text post-processing left out of the book text, so that the decision can be traced.
/// </summary>
/// <param name="PageId">The page the line was on.</param>
/// <param name="Text">The line's text.</param>
/// <param name="Reason">Why it was left out.</param>
public sealed record RemovedLine(Guid PageId, string Text, RemovedLineReason Reason);
