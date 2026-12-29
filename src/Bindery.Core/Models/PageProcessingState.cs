namespace Bindery.Core.Models;

/// <summary>
/// Progress of a page through image processing and OCR. Values are persisted – never renumber them.
/// </summary>
public enum PageProcessingState
{
    /// <summary>Waiting to be processed.</summary>
    Pending = 0,

    /// <summary>Currently being processed.</summary>
    Processing = 1,

    /// <summary>Processed successfully; text is available.</summary>
    Completed = 2,

    /// <summary>Processing failed; see the page's error message.</summary>
    Failed = 3,
}
