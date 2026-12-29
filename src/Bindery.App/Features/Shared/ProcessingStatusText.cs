using Bindery.App.Resources.Strings;
using Bindery.Core.Processing;

namespace Bindery.App.Features.Shared;

/// <summary>
/// Short descriptions of a book's processing progress for lists and headers.
/// </summary>
public static class ProcessingStatusText
{
    /// <summary>One line for the library: running percentage, done, or failed pages; empty without pages.</summary>
    public static string Describe(BookProcessingProgress progress)
    {
        ArgumentNullException.ThrowIfNull(progress);

        if (progress.Total == 0)
        {
            return string.Empty;
        }

        if (progress.IsFinished)
        {
            return progress.Failed == 0
                ? AppResources.ProcessingDone
                : Format(AppResources.ProcessingFailed, progress.Failed);
        }

        return progress.Failed == 0
            ? Format(AppResources.ProcessingRunning, progress.Percent)
            : Format(AppResources.ProcessingRunningWithFailed, progress.Percent, progress.Failed);
    }

    /// <summary>Completed of all pages, for the page overview; empty without pages.</summary>
    public static string Count(BookProcessingProgress progress)
    {
        ArgumentNullException.ThrowIfNull(progress);

        if (progress.Total == 0)
        {
            return string.Empty;
        }

        return progress.Failed == 0
            ? Format(AppResources.PagesProcessingFormat, progress.Completed, progress.Total)
            : Format(AppResources.PagesProcessingFailedFormat, progress.Completed, progress.Total, progress.Failed);
    }

    private static string Format(string format, params object[] values)
    {
        return string.Format(AppResources.Culture, format, values);
    }
}
