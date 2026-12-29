using Bindery.Core.Scanning;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>
/// A camera that writes a few bytes instead of taking a photo.
/// </summary>
internal sealed class FakeScanCamera : IScanCamera
{
    public event EventHandler? ReadyChanged;

    public event EventHandler? OrientationChanged
    {
        add { }
        remove { }
    }

    public bool IsReady => true;

    public bool HasFlashUnit => false;

    public bool IsSidewaysToScreen => false;

    /// <summary>Files the camera was asked to write, in order.</summary>
    public List<string> CapturedPaths { get; } = [];

    /// <summary>If set, <see cref="CaptureToFileAsync"/> throws it instead of writing a file.</summary>
    public Exception? Failure { get; set; }

    public Task StartAsync(CancellationToken cancellationToken = default)
    {
        ReadyChanged?.Invoke(this, EventArgs.Empty);
        return Task.CompletedTask;
    }

    public void Stop()
    {
    }

    public async Task CaptureToFileAsync(string filePath, CancellationToken cancellationToken = default)
    {
        CapturedPaths.Add(filePath);

        if (Failure is not null)
        {
            throw Failure;
        }

        await File.WriteAllBytesAsync(filePath, [0xFF, 0xD8, (byte)CapturedPaths.Count], cancellationToken);
    }

    public void SetTorch(bool enabled)
    {
    }

    public void SetFlashMode(ScanFlashMode mode)
    {
    }
}
