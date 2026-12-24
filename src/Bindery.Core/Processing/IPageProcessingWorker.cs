namespace Bindery.Core.Processing;

/// <summary>
/// Processes the pages of all books in the background, one page at a time: splits captures without pages,
/// then runs the processing steps for every pending page and stores the text. Its state lives in the database,
/// so it resumes after an app restart at the first unfinished page.
/// </summary>
public interface IPageProcessingWorker
{
    /// <summary>
    /// Processes pages until <paramref name="cancellationToken"/> is cancelled, waiting for new work when
    /// nothing is pending. Start it once per app start.
    /// </summary>
    Task RunAsync(CancellationToken cancellationToken);
}
