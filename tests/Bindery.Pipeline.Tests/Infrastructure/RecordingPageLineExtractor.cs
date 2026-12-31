using Bindery.Core.Ocr;
using Bindery.Core.Text;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>
/// Returns one line naming where it came from: <c>layout</c> or the text itself, followed by " + layout" if the
/// layout came with the text.
/// </summary>
internal sealed class RecordingPageLineExtractor : IPageLineExtractor
{
    public PageLines FromLayout(Guid pageId, OcrResult recognition)
    {
        return new PageLines(pageId, [new TextLine("layout", 0, null)]);
    }

    public PageLines FromText(Guid pageId, string text, OcrResult? recognition = null)
    {
        var line = recognition is null ? text : text + " + layout";

        return new PageLines(pageId, [new TextLine(line, 0, null, IsFromText: true)]);
    }
}
