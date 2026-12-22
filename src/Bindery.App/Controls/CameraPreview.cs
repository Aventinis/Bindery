namespace Bindery.App.Controls;

/// <summary>
/// Shows the live image of the scan camera. Tapping it focuses the camera on that spot.
/// </summary>
public sealed class CameraPreview : View
{
    /// <summary>Raised after the user tapped the preview; the point is in device-independent units.</summary>
    public event EventHandler<Point>? FocusRequested;

    /// <summary>Called by the platform handler when the camera starts focusing on a tapped point.</summary>
    internal void OnFocusRequested(Point point)
    {
        FocusRequested?.Invoke(this, point);
    }
}
