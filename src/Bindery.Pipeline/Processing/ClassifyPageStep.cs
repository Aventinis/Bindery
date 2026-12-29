using Bindery.Core.Processing;
using Bindery.Core.Text;

namespace Bindery.Pipeline.Processing;

/// <summary>
/// Suggests the page's role from the recognized layout; the page stays text unless it is clearly the printed
/// contents or an illustration.
/// </summary>
internal sealed class ClassifyPageStep(IPageRoleClassifier classifier) : IPageProcessingStep
{
    public string Name => "classify";

    public Task ExecuteAsync(PageProcessingContext context, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);

        var recognition = context.Recognition
            ?? throw new InvalidOperationException("No earlier step recognized the layout to classify.");

        context.SuggestedRole = classifier.Suggest(recognition);

        return Task.CompletedTask;
    }
}
