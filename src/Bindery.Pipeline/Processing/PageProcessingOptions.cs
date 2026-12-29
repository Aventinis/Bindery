namespace Bindery.Pipeline.Processing;

/// <summary>
/// Settings of the processing worker.
/// </summary>
/// <param name="WorkDirectory">Where intermediate images of the page in progress are written (one at a time).</param>
internal sealed record PageProcessingOptions(string WorkDirectory)
{
    /// <summary>File name of the prepared image of the page in progress, reused for every page.</summary>
    public const string WorkFileName = "page.jpg";

    public string WorkFilePath => Path.Combine(WorkDirectory, WorkFileName);
}
