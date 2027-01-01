using Bindery.Core.Models;
using Bindery.Core.Ocr;
using Bindery.Core.Text;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>
/// Returns one line naming where it came from: <c>layout</c> or the text itself, followed by " + layout" if the
/// layout came with the text, and records the pictures each page came with.
/// </summary>
internal sealed class RecordingPageLineExtractor : IPageLineExtractor
{
    /// <summary>The pictures each page came with, by page.</summary>
    public Dictionary<Guid, IReadOnlyList<PagePicture>> Pictures { get; } = [];

    public PageLines FromLayout(Guid pageId, OcrResult recognition, IReadOnlyList<PagePicture>? pictures = null)
    {
        Record(pageId, pictures);

        return new PageLines(pageId, [new TextLine("layout", 0, null)]);
    }

    public PageLines FromText(
        Guid pageId,
        string text,
        OcrResult? recognition = null,
        IReadOnlyList<PagePicture>? pictures = null)
    {
        Record(pageId, pictures);
        var line = recognition is null ? text : text + " + layout";

        return new PageLines(pageId, [new TextLine(line, 0, null, IsFromText: true)]);
    }

    private void Record(Guid pageId, IReadOnlyList<PagePicture>? pictures)
    {
        if (pictures is { Count: > 0 })
        {
            Pictures[pageId] = pictures;
        }
    }
}
