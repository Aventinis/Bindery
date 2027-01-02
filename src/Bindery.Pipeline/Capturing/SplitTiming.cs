namespace Bindery.Pipeline.Capturing;

/// <summary>
/// When a new capture is split into its pages.
/// </summary>
internal enum SplitTiming
{
    /// <summary>By the processing worker, so the shutter does not wait for the gutter detection.</summary>
    Later,

    /// <summary>Before the capture is returned, because the caller needs its pages (e.g. to move decisions onto them).</summary>
    Now,
}
