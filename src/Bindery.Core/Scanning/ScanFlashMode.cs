namespace Bindery.Core.Scanning;

/// <summary>
/// How the flash fires when a photo is taken.
/// </summary>
public enum ScanFlashMode
{
    /// <summary>The flash never fires.</summary>
    Off = 0,

    /// <summary>The camera decides depending on the light.</summary>
    Auto = 1,

    /// <summary>The flash fires for every photo.</summary>
    On = 2,
}
