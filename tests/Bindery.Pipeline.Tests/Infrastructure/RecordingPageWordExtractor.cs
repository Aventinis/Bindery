using Bindery.Core.Ocr;
using Bindery.Core.Text;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>Returns one word per page that tells where it came from: "layout" or the page's text.</summary>
internal sealed class RecordingPageWordExtractor : IPageWordExtractor
{
    public PageWords FromLayout(Guid pageId, OcrResult layout)
    {
        return new PageWords(pageId, [new RecognizedWord("layout", 0.5)], IsChecked: false);
    }

    public PageWords FromText(Guid pageId, string text, bool isChecked)
    {
        return new PageWords(pageId, [new RecognizedWord(text, null)], isChecked);
    }
}
