using Bindery.Core.Ocr;
using MlKitText = Xamarin.Google.MLKit.Vision.Text.Text;

namespace Bindery.App.Ocr;

/// <summary>
/// Converts the ML Kit result tree into the engine-independent <see cref="OcrResult"/>.
/// </summary>
internal static class MlKitResultMapper
{
    public static OcrResult Map(MlKitText text, int imageWidth, int imageHeight)
    {
        var blocks = text.TextBlocks.Select(MapBlock).ToList();

        return new OcrResult(imageWidth, imageHeight, blocks);
    }

    private static OcrBlock MapBlock(MlKitText.TextBlock block)
    {
        var lines = block.Lines.Select(MapLine).ToList();

        return new OcrBlock(MapBounds(block.BoundingBox), lines);
    }

    private static OcrLine MapLine(MlKitText.Line line)
    {
        var words = line.Elements.Select(MapWord).ToList();

        return new OcrLine(line.Text, MapBounds(line.BoundingBox), line.Confidence, words);
    }

    private static OcrWord MapWord(MlKitText.Element element)
    {
        return new OcrWord(element.Text, MapBounds(element.BoundingBox), element.Confidence);
    }

    private static OcrBoundingBox MapBounds(Android.Graphics.Rect? rect)
    {
        return rect is null
            ? default
            : new OcrBoundingBox(rect.Left, rect.Top, rect.Width(), rect.Height());
    }
}
