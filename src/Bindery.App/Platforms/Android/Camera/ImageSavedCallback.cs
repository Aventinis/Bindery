using AndroidX.Camera.Core;

namespace Bindery.App.Camera;

/// <summary>
/// Completes a task when CameraX has written a photo to its file.
/// </summary>
internal sealed class ImageSavedCallback : Java.Lang.Object, ImageCapture.IOnImageSavedCallback
{
    private readonly TaskCompletionSource _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task Completion => _completion.Task;

    public void OnImageSaved(ImageCapture.OutputFileResults? outputFileResults)
    {
        _completion.TrySetResult();
    }

    public void OnError(ImageCaptureException? exception)
    {
        _completion.TrySetException(new InvalidOperationException($"Taking the photo failed: {exception?.Message}", exception));
    }
}
