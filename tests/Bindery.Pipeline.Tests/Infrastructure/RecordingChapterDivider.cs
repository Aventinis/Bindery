using Bindery.Core.Models;
using Bindery.Core.Text;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>Remembers what it was given and returns one section per chapter, without paragraphs.</summary>
internal sealed class RecordingChapterDivider : IChapterDivider
{
    public BookText? Text { get; private set; }

    public IReadOnlyList<Guid>? PageOrder { get; private set; }

    public IReadOnlyList<Chapter>? Chapters { get; private set; }

    public IReadOnlyList<ChapterText> Divide(BookText text, IReadOnlyList<Guid> pageOrder, IReadOnlyList<Chapter> chapters)
    {
        Text = text;
        PageOrder = pageOrder;
        Chapters = chapters;

        return [.. chapters.Select(chapter => new ChapterText(chapter.Id, chapter.Title, []))];
    }
}
