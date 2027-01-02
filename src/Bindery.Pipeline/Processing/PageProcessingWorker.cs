using Bindery.Core.Models;
using Bindery.Core.Processing;
using Bindery.Core.Splitting;
using Bindery.Core.Storage;
using Microsoft.Extensions.Logging;

namespace Bindery.Pipeline.Processing;

/// <inheritdoc cref="IPageProcessingWorker"/>
internal sealed partial class PageProcessingWorker(
    IPageProcessingRepository queue,
    IPageSplitService splitter,
    IEnumerable<IPageProcessingStep> steps,
    IOutdatedPageDeriver outdatedPages,
    IOutdatedPictureFinder outdatedPictures,
    ProcessingSignal signal,
    PageProcessingOptions options,
    TimeProvider timeProvider,
    ILogger<PageProcessingWorker> logger) : IPageProcessingWorker
{
    /// <summary>Pause after an unexpected error (e.g. a locked database) before the next attempt.</summary>
    public static readonly TimeSpan ErrorDelay = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Captures split per round before the next page is recognized, so a book with hundreds of unsplit captures
    /// does not hold recognition back for minutes.
    /// </summary>
    private const int MaxSplitsPerRound = 5;

    private const int MaxErrorLength = 500;

    private readonly IReadOnlyList<IPageProcessingStep> _steps = [.. steps];

    /// <summary>Captures whose split failed in this run; tried again after the next app start.</summary>
    private readonly HashSet<Guid> _unsplittable = [];

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        try
        {
            Directory.CreateDirectory(options.WorkDirectory);
            LogResumed(await queue.ResetInterruptedAsync(cancellationToken));

            while (true)
            {
                await RunOnceGuardedAsync(cancellationToken);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            LogStopped();
        }
        finally
        {
            signal.ReportWorking(false);
        }
    }

    private async Task RunOnceGuardedAsync(CancellationToken cancellationToken)
    {
        try
        {
            await RunOnceAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogUnexpectedError(exception);
            await Task.Delay(ErrorDelay, timeProvider, cancellationToken);
        }
    }

    /// <summary>
    /// Splits a few captures that need it, then processes one page; with no page waiting it derives outdated pages
    /// again, and only then waits for new work. It counts as working from the first waiting capture or page until
    /// none is left.
    /// </summary>
    private async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        await SplitCapturesWithoutPagesAsync(cancellationToken);

        var page = await queue.ClaimNextAsync(signal.PreferredBookId, cancellationToken);

        if (page is null)
        {
            signal.ReportWorking(false);

            if (await outdatedPages.DeriveBatchAsync(cancellationToken))
            {
                return;
            }

            if (await outdatedPictures.FindBatchAsync(cancellationToken))
            {
                return;
            }

            LogIdle();
            await signal.WaitAsync(cancellationToken);
            return;
        }

        signal.ReportWorking(true);
        await ProcessAsync(page, cancellationToken);
    }

    private async Task SplitCapturesWithoutPagesAsync(CancellationToken cancellationToken)
    {
        var captures = await queue.GetCapturesWithoutPagesAsync(cancellationToken);

        var due = captures.Where(capture => !_unsplittable.Contains(capture.Id)).Take(MaxSplitsPerRound).ToList();

        if (due.Count > 0)
        {
            signal.ReportWorking(true);
        }

        foreach (var capture in due)
        {
            try
            {
                await splitter.EnsurePagesAsync(capture, cancellationToken);
                signal.ReportProgress(capture.BookId);
            }
            catch (EntityNotFoundException)
            {
                // Deleted while waiting: nothing to split.
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                _unsplittable.Add(capture.Id);
                LogSplitFailed(exception, capture.Id);
            }
        }
    }

    private async Task ProcessAsync(Page page, CancellationToken cancellationToken)
    {
        var context = new PageProcessingContext(page, options.WorkFilePath);
        var started = timeProvider.GetTimestamp();

        try
        {
            foreach (var step in _steps)
            {
                await step.ExecuteAsync(context, cancellationToken);
            }

            var completed = await queue.CompleteAsync(page.Id, Result(context), cancellationToken);

            LogProcessed(page.Id, completed, (long)timeProvider.GetElapsedTime(started).TotalMilliseconds);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The page stays in processing and returns to pending at the next start.
            throw;
        }
        catch (EntityNotFoundException)
        {
            LogPageGone(page.Id);
        }
        catch (Exception exception)
        {
            LogPageFailed(exception, page.Id);
            await queue.FailAsync(page.Id, Describe(exception), cancellationToken);
        }
        finally
        {
            File.Delete(options.WorkFilePath);
            signal.ReportProgress(page.BookId);
        }
    }

    /// <summary>What the steps found out; without a derivation the engine's order is stored and the page is text.</summary>
    private static PageRecognition Result(PageProcessingContext context)
    {
        var recognition = context.Recognition
            ?? throw new InvalidOperationException("No processing step recognized the text.");

        if (context.Derived is { } derived)
        {
            return new PageRecognition(
                derived.Text,
                derived.Confidence,
                recognition,
                derived.SuggestedRole,
                context.DerivationVersion,
                context.Pictures,
                context.PictureVersion);
        }

        var confidence = recognition.AverageWordConfidence is { } value ? Math.Clamp(value, 0, 1) : (double?)null;

        return new PageRecognition(
            recognition.Text,
            confidence,
            recognition,
            PageRole.Text,
            DerivationVersion: 0,
            context.Pictures,
            context.PictureVersion);
    }

    private static string Describe(Exception exception)
    {
        var text = $"{exception.GetType().Name}: {exception.Message}";

        return text.Length <= MaxErrorLength ? text : text[..MaxErrorLength];
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Processing resumed; {Count} interrupted pages are pending again.")]
    private partial void LogResumed(int count);

    [LoggerMessage(Level = LogLevel.Information, Message = "Processing stopped.")]
    private partial void LogStopped();

    [LoggerMessage(Level = LogLevel.Debug, Message = "Processing is idle.")]
    private partial void LogIdle();

    [LoggerMessage(Level = LogLevel.Debug, Message = "Page {PageId} processed in {Milliseconds} ms (stored: {Stored}).")]
    private partial void LogProcessed(Guid pageId, bool stored, long milliseconds);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Page {PageId} was deleted while it was processed.")]
    private partial void LogPageGone(Guid pageId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Processing page {PageId} failed.")]
    private partial void LogPageFailed(Exception exception, Guid pageId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Splitting capture {CaptureId} failed; it is tried again after a restart.")]
    private partial void LogSplitFailed(Exception exception, Guid captureId);

    [LoggerMessage(Level = LogLevel.Error, Message = "Processing hit an unexpected error; trying again shortly.")]
    private partial void LogUnexpectedError(Exception exception);
}
