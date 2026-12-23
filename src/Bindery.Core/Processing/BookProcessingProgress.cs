namespace Bindery.Core.Processing;

/// <summary>
/// How far the pages of a book are through processing.
/// </summary>
/// <param name="Total">All pages of the book.</param>
/// <param name="Completed">Pages with recognized text.</param>
/// <param name="Failed">Pages whose processing failed; they wait for a retry.</param>
public sealed record BookProcessingProgress(int Total, int Completed, int Failed)
{
    /// <summary>A book without pages.</summary>
    public static BookProcessingProgress None { get; } = new(0, 0, 0);

    /// <summary>Pages that still wait for processing or are being processed.</summary>
    public int Remaining => Total - Completed - Failed;

    /// <summary>Whether every page was processed, successfully or not.</summary>
    public bool IsFinished => Total > 0 && Remaining == 0;

    /// <summary>Share of completed pages, 0 to 100, rounded down; 0 for a book without pages.</summary>
    public int Percent => Total == 0 ? 0 : (int)(100L * Completed / Total);
}
