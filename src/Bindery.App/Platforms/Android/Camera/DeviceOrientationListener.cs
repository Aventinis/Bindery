using Android.Content;
using Android.Views;

namespace Bindery.App.Camera;

/// <summary>
/// Reports changes of the device's physical orientation as surface rotation.
/// </summary>
internal sealed class DeviceOrientationListener(Context context, Action<SurfaceOrientation> onRotationChanged)
    : OrientationEventListener(context)
{
    private SurfaceOrientation? _current;

    public override void OnOrientationChanged(int orientation)
    {
        var rotation = CaptureRotation.FromDegrees(orientation);

        if (rotation is null || rotation == _current)
        {
            return;
        }

        _current = rotation;
        onRotationChanged(rotation.Value);
    }
}
