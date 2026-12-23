namespace Bindery.Core.Splitting;

/// <summary>
/// Where the split line of a capture comes from. Values are persisted – never renumber them.
/// </summary>
public enum SplitSource
{
    /// <summary>Found by gutter detection.</summary>
    Detected = 0,

    /// <summary>Set by the user; never replaced by detection.</summary>
    Manual = 1,
}
