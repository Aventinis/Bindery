namespace Bindery.Core.Processing;

/// <summary>
/// One stage of processing a page (e.g. image preparation, text recognition). Steps run in their registration
/// order; each reads what earlier steps put into the context and adds its own result. A step must be safe to
/// run again for the same page: after an interrupted run, the page starts over.
/// </summary>
public interface IPageProcessingStep
{
    /// <summary>Short, stable name for logs.</summary>
    string Name { get; }

    /// <summary>Processes the page in <paramref name="context"/>.</summary>
    /// <exception cref="Storage.EntityNotFoundException">The page or its capture was deleted meanwhile.</exception>
    Task ExecuteAsync(PageProcessingContext context, CancellationToken cancellationToken = default);
}
