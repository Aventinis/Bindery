using Android.Content;
using Android.Hardware.Display;
using Android.Runtime;
using Android.Views;

namespace Bindery.App.Camera;

/// <summary>
/// Reports the rotation of the screen content. The activity handles orientation changes itself, so it is not
/// recreated when the screen rotates; this listener is how the camera learns about it.
/// </summary>
internal sealed class DisplayRotationListener : Java.Lang.Object, DisplayManager.IDisplayListener
{
    private readonly DisplayManager _manager;
    private readonly Action _onRotationChanged;
    private SurfaceOrientation _current;

    public DisplayRotationListener(Context context, Action onRotationChanged)
    {
        _manager = context.GetSystemService(Context.DisplayService).JavaCast<DisplayManager>()
            ?? throw new InvalidOperationException("The display service is not available.");
        _onRotationChanged = onRotationChanged;
        _current = ReadRotation();
    }

    /// <summary>The rotation of the screen content when it was last read.</summary>
    public SurfaceOrientation Current => _current;

    public void Enable()
    {
        _current = ReadRotation();
        _manager.RegisterDisplayListener(this, handler: null);
    }

    public void Disable()
    {
        _manager.UnregisterDisplayListener(this);
    }

    public void OnDisplayAdded(int displayId)
    {
    }

    public void OnDisplayRemoved(int displayId)
    {
    }

    public void OnDisplayChanged(int displayId)
    {
        if (displayId != Display.DefaultDisplay)
        {
            return;
        }

        var rotation = ReadRotation();

        if (rotation == _current)
        {
            return;
        }

        _current = rotation;
        _onRotationChanged();
    }

    private SurfaceOrientation ReadRotation()
    {
        return _manager.GetDisplay(Display.DefaultDisplay)?.Rotation ?? SurfaceOrientation.Rotation0;
    }
}
