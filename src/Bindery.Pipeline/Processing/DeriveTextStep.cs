using Bindery.Core.Processing;
using Bindery.Core.Text;

namespace Bindery.Pipeline.Processing;

/// <summary>
/// Derives what is stored for the page from the recognized layout: the text in reading order, its confidence and
/// the suggested role (the page stays text unless it is clearly the printed contents or an illustration).
/// </summary>
internal sealed class DeriveTextStep(IPageDerivation derivation) : IPageProcessingStep
{
    public string Name => "derive";

    public Task ExecuteAsync(PageProcessingContext context, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);

        var recognition = context.Recognition
            ?? throw new InvalidOperationException("No earlier step recognized the layout to derive the text from.");

        context.Derived = derivation.Derive(recognition);
        context.DerivationVersion = derivation.Version;

        return Task.CompletedTask;
    }
}
