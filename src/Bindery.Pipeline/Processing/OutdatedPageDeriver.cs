using Bindery.Core.Storage;
using Bindery.Core.Text;
using Microsoft.Extensions.Logging;

namespace Bindery.Pipeline.Processing;

/// <inheritdoc cref="IOutdatedPageDeriver"/>
/// <remarks>
/// One stored layout at a time, no OCR. The state lives in the pages' derivation version, so a run that is cut
/// short simply continues after the next start.
/// </remarks>
internal sealed partial class OutdatedPageDeriver(
    IPageDerivationRepository repository,
    IPageLayoutRepository layouts,
    IPageDerivation derivation,
    ProcessingSignal signal,
    ILogger<OutdatedPageDeriver> logger) : IOutdatedPageDeriver
{
    /// <summary>Pages per batch: small, so a new capture never waits long for the worker.</summary>
    public const int BatchSize = 20;

    public async Task<bool> DeriveBatchAsync(CancellationToken cancellationToken = default)
    {
        var outdated = await repository.GetOutdatedAsync(derivation.Version, BatchSize, cancellationToken);

        if (outdated.Count == 0)
        {
            return false;
        }

        var changed = 0;

        foreach (var page in outdated)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (await DeriveAsync(page.PageId, cancellationToken))
            {
                changed++;
            }
        }

        foreach (var bookId in outdated.Select(page => page.BookId).Distinct())
        {
            signal.ReportProgress(bookId);
        }

        LogDerived(outdated.Count, changed, derivation.Version);

        return true;
    }

    /// <summary>Derives one page again; a layout that cannot be derived is marked, so it does not come back.</summary>
    private async Task<bool> DeriveAsync(Guid pageId, CancellationToken cancellationToken)
    {
        var layout = await layouts.GetAsync(pageId, cancellationToken);

        if (layout is null)
        {
            await repository.MarkAsync(pageId, derivation.Version, cancellationToken);
            return false;
        }

        DerivedPage derived;

        try
        {
            derived = derivation.Derive(layout);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogDerivationFailed(exception, pageId);
            await repository.MarkAsync(pageId, derivation.Version, cancellationToken);
            return false;
        }

        return await repository.UpdateAsync(pageId, derived, derivation.Version, cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Derived {Count} pages again with rules version {Version} ({Updated} updated).")]
    private partial void LogDerived(int count, int updated, int version);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Page {PageId} could not be derived again; it keeps its text and role.")]
    private partial void LogDerivationFailed(Exception exception, Guid pageId);
}
