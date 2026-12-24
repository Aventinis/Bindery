namespace Bindery.Core.Scanning;

/// <summary>
/// The device camera used for scanning. Photos are written straight to a file, so a full-resolution
/// image never has to be held in memory.
/// </summary>
public interface IScanCamera
{
    /// <summary>Raised when <see cref="IsReady"/> changes; may be raised on any thread.</summary>
    event EventHandler? ReadyChanged;

    /// <summary>Whether the camera is open and can take a photo.</summary>
    bool IsReady { get; }

    /// <summary>Whether the active camera has a flash unit (required for flash and torch).</summary>
    bool HasFlashUnit { get; }

    /// <summary>Raised when <see cref="IsSidewaysToScreen"/> changes; may be raised on any thread.</summary>
    event EventHandler? OrientationChanged;

    /// <summary>
    /// Whether the photo is turned by 90° relative to the screen: the phone was turned while the screen kept
    /// its orientation (auto-rotate off). The fold of a double page then runs across the screen instead of
    /// from top to bottom.
    /// </summary>
    bool IsSidewaysToScreen { get; }

    /// <summary>
    /// Opens the camera. It becomes ready as soon as a preview is attached as well.
    /// </summary>
    Task StartAsync(CancellationToken cancellationToken = default);

    /// <summary>Closes the camera and releases it for other apps.</summary>
    void Stop();

    /// <summary>
    /// Takes a full-resolution photo and writes it as JPEG to <paramref name="filePath"/>. The image
    /// orientation is recorded in its EXIF data.
    /// </summary>
    /// <exception cref="InvalidOperationException">The camera is not ready.</exception>
    Task CaptureToFileAsync(string filePath, CancellationToken cancellationToken = default);

    /// <summary>Switches the torch (continuous light) on or off.</summary>
    void SetTorch(bool enabled);

    /// <summary>Sets how the flash fires for the next photos.</summary>
    void SetFlashMode(ScanFlashMode mode);
}
