using Bindery.Core.Ocr;
using Bindery.Core.Processing;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>
/// A processing step that records the pages it saw and recognizes "Text of {page id}", or behaves as told.
/// </summary>
internal sealed class FakeProcessingStep : IPageProcessingStep
{
    public string Name => "fake";

    public List<Guid> Pages { get; } = [];

    /// <summary>Work file paths the step was given.</summary>
    public List<string> WorkFiles { get; } = [];

    /// <summary>Called before the step finishes; may throw or block.</summary>
    public Func<PageProcessingContext, CancellationToken, Task>? Behavior { get; set; }

    public async Task ExecuteAsync(PageProcessingContext context, CancellationToken cancellationToken = default)
    {
        lock (Pages)
        {
            Pages.Add(context.Page.Id);
            WorkFiles.Add(context.WorkFilePath);
        }

        await File.WriteAllTextAsync(context.WorkFilePath, "prepared", cancellationToken);

        if (Behavior is { } behavior)
        {
            await behavior(context, cancellationToken);
        }

        context.Recognition = Result($"Text of {context.Page.Id}");
    }

    /// <summary>An OCR result with one word of the given text and confidence 0.8.</summary>
    public static OcrResult Result(string text)
    {
        var bounds = new OcrBoundingBox(0, 0, 10, 10);
        var word = new OcrWord(text, bounds, 0.8);
        var line = new OcrLine(text, bounds, 0.8, [word]);

        return new OcrResult(10, 10, [new OcrBlock(bounds, [line])]);
    }
}
