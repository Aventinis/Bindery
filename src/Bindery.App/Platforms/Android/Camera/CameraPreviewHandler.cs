using Android.Views;
using AndroidX.Camera.View;
using Bindery.App.Controls;
using Microsoft.Maui.Handlers;
using AndroidView = Android.Views.View;

namespace Bindery.App.Camera;

/// <summary>
/// Shows <see cref="CameraPreview"/> as a CameraX <see cref="PreviewView"/> and turns taps into focus
/// requests.
/// </summary>
internal sealed class CameraPreviewHandler : ViewHandler<CameraPreview, PreviewView>
{
    public CameraPreviewHandler()
        : base(ViewMapper)
    {
    }

    private CameraXScanCamera Camera => MauiContext?.Services.GetRequiredService<CameraXScanCamera>()
        ?? throw new InvalidOperationException("The handler is not connected.");

    protected override PreviewView CreatePlatformView()
    {
        var previewView = new PreviewView(Context);

        // TextureView-based rendering lets MAUI controls (focus ring, messages) draw on top.
        previewView.SetImplementationMode(PreviewView.ImplementationMode.Compatible);

        // Show the whole photo area rather than a cropped part, so the framing matches the capture.
        previewView.SetScaleType(PreviewView.ScaleType.FitCenter);

        return previewView;
    }

    protected override void ConnectHandler(PreviewView platformView)
    {
        base.ConnectHandler(platformView);
        platformView.Touch += OnTouch;
        Camera.AttachPreview(platformView);
    }

    protected override void DisconnectHandler(PreviewView platformView)
    {
        platformView.Touch -= OnTouch;
        Camera.DetachPreview(platformView);
        base.DisconnectHandler(platformView);
    }

    private void OnTouch(object? sender, AndroidView.TouchEventArgs e)
    {
        if (e.Event is not { Action: MotionEventActions.Up } motion)
        {
            e.Handled = true;
            return;
        }

        Camera.FocusAt(motion.GetX(), motion.GetY());

        var density = Context.Resources?.DisplayMetrics?.Density ?? 1f;
        VirtualView?.OnFocusRequested(new Point(motion.GetX() / density, motion.GetY() / density));
        e.Handled = true;
    }
}
