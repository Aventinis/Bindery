using Android.Content;
using Android.Views;

namespace Bindery.App.Camera;

/// <summary>
/// Follows how the phone is held and how the screen is rotated. The photo is taken in the phone's
/// orientation, the preview is shown in the screen's; when the two are a quarter turn apart, the phone was
/// turned while the screen kept its orientation.
/// </summary>
internal sealed class ScanOrientationTracker
{
    private readonly DeviceOrientationListener _deviceListener;
    private readonly DisplayRotationListener _displayListener;

    public ScanOrientationTracker(Context context)
    {
        _deviceListener = new DeviceOrientationListener(context, OnDeviceRotationChanged);
        _displayListener = new DisplayRotationListener(context, OnDisplayRotationChanged);
    }

    /// <summary>Raised when <see cref="DeviceRotation"/> or <see cref="DisplayRotation"/> changes.</summary>
    public event EventHandler? Changed;

    /// <summary>
    /// The rotation a photo needs to be upright, or <see langword="null"/> until the phone's orientation is
    /// known (e.g. while it lies flat since the start).
    /// </summary>
    public SurfaceOrientation? DeviceRotation { get; private set; }

    /// <summary>The rotation of the screen content.</summary>
    public SurfaceOrientation DisplayRotation => _displayListener.Current;

    /// <summary>
    /// The rotation photos are taken in: the phone's orientation, or the screen's while the phone's is not
    /// known. A phone held nearly flat over a book keeps the orientation it had before it was tilted down.
    /// </summary>
    public SurfaceOrientation CaptureRotation => DeviceRotation ?? DisplayRotation;

    /// <summary>Whether the photo is turned by a quarter relative to the screen.</summary>
    public bool IsSidewaysToScreen => DeviceRotation is { } device && IsQuarterTurnApart(device, DisplayRotation);

    public void Enable()
    {
        _deviceListener.Enable();
        _displayListener.Enable();
    }

    public void Disable()
    {
        _deviceListener.Disable();
        _displayListener.Disable();
    }

    private static bool IsQuarterTurnApart(SurfaceOrientation first, SurfaceOrientation second)
    {
        return ((int)first + (int)second) % 2 == 1;
    }

    private void OnDeviceRotationChanged(SurfaceOrientation rotation)
    {
        DeviceRotation = rotation;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void OnDisplayRotationChanged()
    {
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
