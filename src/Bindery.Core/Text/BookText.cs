namespace Bindery.Core.Text;

/// <summary>
/// The running text of a book, derived from its pages: paragraphs in reading order and the lines that were
/// left out. It is computed on demand (export) and never stored – the page texts stay the source of truth.
/// </summary>
/// <param name="Paragraphs">The paragraphs in reading order.</param>
/// <param name="RemovedLines">The page numbers, running headers and footers that were left out, in page order.</param>
public sealed record BookText(IReadOnlyList<TextParagraph> Paragraphs, IReadOnlyList<RemovedLine> RemovedLines)
{
    /// <summary>A book without text.</summary>
    public static BookText Empty { get; } = new([], []);
}
