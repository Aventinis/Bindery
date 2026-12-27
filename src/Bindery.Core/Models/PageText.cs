namespace Bindery.Core.Models;

/// <summary>
/// The text of one page.
/// </summary>
/// <param name="PageId">The page this text belongs to.</param>
/// <param name="Text">The recognized or edited text.</param>
/// <param name="Source">Whether the text comes from OCR or was edited by the user.</param>
/// <param name="Confidence">OCR confidence between 0 and 1, if known.</param>
/// <param name="UpdatedAt">When the text was last saved.</param>
public sealed record PageText(
    Guid PageId,
    string Text,
    PageTextSource Source,
    double? Confidence,
    DateTimeOffset UpdatedAt)
{
    /// <summary>Whether the text is uncertain and worth checking (<see cref="TextConfidence"/>).</summary>
    public bool IsUncertain => TextConfidence.IsUncertain(Source, Confidence);
}
