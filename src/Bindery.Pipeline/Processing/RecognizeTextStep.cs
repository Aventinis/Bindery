using Bindery.Core.Ocr;
using Bindery.Core.Processing;

namespace Bindery.Pipeline.Processing;

/// <summary>
/// Recognizes the text of the prepared page image with the platform's OCR engine.
/// </summary>
internal sealed class RecognizeTextStep(IOcrEngine engine) : IPageProcessingStep
{
    public string Name => "recognize";

    public async Task ExecuteAsync(PageProcessingContext context, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);

        var imagePath = context.ImagePath
            ?? throw new InvalidOperationException("No earlier step prepared an image to recognize.");

        context.Recognition = await engine.RecognizeAsync(imagePath, OcrOptions.Default, cancellationToken);
    }
}
