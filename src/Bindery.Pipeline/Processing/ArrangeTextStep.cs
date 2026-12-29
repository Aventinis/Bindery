using Bindery.Core.Processing;
using Bindery.Core.Text;

namespace Bindery.Pipeline.Processing;

/// <summary>
/// Puts the recognized lines into reading order from their positions; the text stored for the page.
/// </summary>
internal sealed class ArrangeTextStep(IReadingOrder readingOrder) : IPageProcessingStep
{
    public string Name => "arrange";

    public Task ExecuteAsync(PageProcessingContext context, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);

        var recognition = context.Recognition
            ?? throw new InvalidOperationException("No earlier step recognized the text to arrange.");

        context.Text = readingOrder.Arrange(recognition);

        return Task.CompletedTask;
    }
}
