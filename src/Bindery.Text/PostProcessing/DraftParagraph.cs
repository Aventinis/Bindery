using Bindery.Core.Text;

namespace Bindery.Text.PostProcessing;

/// <summary>A paragraph whose lines are not joined yet.</summary>
/// <param name="PageId">The page it starts on.</param>
/// <param name="Lines">Its lines in reading order; a paragraph continued on the next page gets that page's lines.</param>
/// <param name="Kind">Running text or a heading.</param>
/// <param name="StartsPage">Whether it is the first paragraph of its page and no paragraph runs on into the page.</param>
internal sealed record DraftParagraph(Guid PageId, List<string> Lines, TextParagraphKind Kind, bool StartsPage = false);
