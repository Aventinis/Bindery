using Android.Views;

namespace Bindery.App.Camera;

/// <summary>
/// Converts the physical orientation of the device into the rotation CameraX records in a photo, so the
/// photo is upright even when the screen itself does not rotate.
/// </summary>
internal static class CaptureRotation
{
    /// <summary>
    /// Returns the surface rotation for an orientation in degrees as reported by
    /// <see cref="OrientationEventListener"/>, or <see langword="null"/> if the device lies flat.
    /// </summary>
    public static SurfaceOrientation? FromDegrees(int degrees)
    {
        if (degrees == OrientationEventListener.OrientationUnknown)
        {
            return null;
        }

        // The device turned clockwise means the display content rotates counter-clockwise.
        return (degrees % 360) switch
        {
            >= 45 and < 135 => SurfaceOrientation.Rotation270,
            >= 135 and < 225 => SurfaceOrientation.Rotation180,
            >= 225 and < 315 => SurfaceOrientation.Rotation90,
            _ => SurfaceOrientation.Rotation0,
        };
    }
}
