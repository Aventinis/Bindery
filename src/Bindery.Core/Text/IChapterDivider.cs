using Bindery.Core.Models;

namespace Bindery.Core.Text;

/// <summary>
/// Divides the book text into chapters at their starts.
/// </summary>
public interface IChapterDivider
{
    /// <summary>
    /// Returns the sections of <paramref name="text"/> in reading order: the text before the first chapter (only
    /// if there is any) and one section per chapter that has text. A chapter whose paragraph does not exist
    /// starts at the last paragraph that begins on its page, or – if none begins there – at the next paragraph
    /// after the page. Chapters on pages that are not in <paramref name="pageOrder"/> are left out.
    /// </summary>
    /// <param name="text">The book text.</param>
    /// <param name="pageOrder">The ids of the book's pages in reading order.</param>
    /// <param name="chapters">The chapters of the book.</param>
    IReadOnlyList<ChapterText> Divide(BookText text, IReadOnlyList<Guid> pageOrder, IReadOnlyList<Chapter> chapters);
}
