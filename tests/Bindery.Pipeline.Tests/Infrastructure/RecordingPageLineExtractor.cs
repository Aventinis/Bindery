using Bindery.Core.Ocr;
using Bindery.Core.Text;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>Returns one line naming where it came from: <c>layout</c> or the text itself.</summary>
internal sealed class RecordingPageLineExtractor : IPageLineExtractor
{
    public PageLines FromLayout(Guid pageId, OcrResult recognition)
    {
        return new PageLines(pageId, [new TextLine("layout", 0, null)]);
    }

    public PageLines FromText(Guid pageId, string text)
    {
        return new PageLines(pageId, [new TextLine(text, 0, null)]);
    }
}
