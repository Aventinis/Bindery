namespace Bindery.Core.Splitting;

/// <summary>
/// The vertical line along which a double-page capture is cut into its left and right page.
/// </summary>
/// <param name="CaptureId">The capture this line belongs to.</param>
/// <param name="SplitX">Position as a fraction of the upright image's width, between 0 and 1.</param>
/// <param name="Source">Whether the line was detected or set by the user.</param>
/// <param name="Confidence">Confidence of the detection; <see langword="null"/> for manual lines.</param>
public sealed record CaptureSplit(Guid CaptureId, double SplitX, SplitSource Source, double? Confidence)
{
    /// <summary>Detections below this confidence should be checked by the user.</summary>
    public const double UncertainBelow = 0.2;

    /// <summary>Whether the user should check this line.</summary>
    public bool IsUncertain => Source == SplitSource.Detected && Confidence < UncertainBelow;
}
