namespace Bindery.Core.Models;

/// <summary>
/// Where a page's text comes from and how certain its recognition was, without the text itself – enough to
/// mark pages in an overview.
/// </summary>
/// <param name="PageId">The page the text belongs to.</param>
/// <param name="Source">Whether the text comes from OCR or was edited by the user.</param>
/// <param name="Confidence">OCR confidence between 0 and 1, if known.</param>
public sealed record PageTextStatus(Guid PageId, PageTextSource Source, double? Confidence)
{
    /// <summary>Whether the text is uncertain and worth checking (<see cref="TextConfidence"/>).</summary>
    public bool IsUncertain => TextConfidence.IsUncertain(Source, Confidence);
}
