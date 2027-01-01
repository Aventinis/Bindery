using Bindery.App.Resources.Strings;
using Bindery.Core.Models;
using Bindery.Core.Scanning;

namespace Bindery.App.Features.Scan;

/// <summary>
/// The hint the scan screen shows for a photo that came out blurry, with the capture a retake replaces.
/// </summary>
/// <param name="Capture">The blurry capture.</param>
/// <param name="Text">What the hint says: the photo's number and, for a double page, which page is blurry.</param>
public sealed record BlurryCaptureHint(ScanCapture Capture, string Text)
{
    /// <summary>The hint for <paramref name="capture"/>, or <see langword="null"/> if none of its pages is blurry.</summary>
    public static BlurryCaptureHint? For(ScanCapture capture, CaptureSharpness sharpness)
    {
        ArgumentNullException.ThrowIfNull(capture);
        ArgumentNullException.ThrowIfNull(sharpness);

        if (!sharpness.IsBlurry)
        {
            return null;
        }

        var number = capture.Position + 1;
        var text = WhichPage(sharpness.BlurrySides) is { } page
            ? string.Format(AppResources.Culture, AppResources.ScanBlurryHint, number, page)
            : string.Format(AppResources.Culture, AppResources.ScanBlurrySingleHint, number);

        return new BlurryCaptureHint(capture, text);
    }

    private static string? WhichPage(IReadOnlyList<PageSide> sides)
    {
        var left = sides.Contains(PageSide.Left);
        var right = sides.Contains(PageSide.Right);

        return (left, right) switch
        {
            (true, true) => AppResources.ScanBlurryBoth,
            (true, false) => AppResources.ScanBlurryLeft,
            (false, true) => AppResources.ScanBlurryRight,
            _ => null,
        };
    }
}
