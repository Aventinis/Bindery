namespace Bindery.Core.Storage;

/// <summary>
/// Kinds of files stored per book; each kind has its own directory.
/// </summary>
public enum BookFileKind
{
    /// <summary>Original photos (<c>captures/</c>).</summary>
    Capture,

    /// <summary>Split and processed page images (<c>pages/</c>).</summary>
    Page,

    /// <summary>Downscaled previews (<c>thumbs/</c>).</summary>
    Thumbnail,

    /// <summary>Generated e-books (<c>export/</c>).</summary>
    Export,
}
