namespace Bindery.Text.PostProcessing;

/// <summary>The paragraphs of one page and how they meet the neighbouring pages.</summary>
/// <param name="PageId">The page.</param>
/// <param name="Paragraphs">Its paragraphs in reading order; at least one.</param>
/// <param name="StartsParagraph">Whether its first line clearly starts a paragraph (indented or a heading).</param>
/// <param name="EndsParagraph">Whether its last line clearly ends a paragraph (short, a heading or a sentence end).</param>
internal sealed record PageParagraphs(
    Guid PageId,
    IReadOnlyList<DraftParagraph> Paragraphs,
    bool StartsParagraph,
    bool EndsParagraph);
