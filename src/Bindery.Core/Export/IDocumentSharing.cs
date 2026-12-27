namespace Bindery.Core.Export;

/// <summary>
/// Hands an exported file to the user: the platform's share sheet or the device's downloads folder.
/// </summary>
public interface IDocumentSharing
{
    /// <summary>Opens the share sheet with the file under <paramref name="fileName"/>.</summary>
    Task ShareAsync(string filePath, string fileName, string title, CancellationToken cancellationToken = default);

    /// <summary>
    /// Copies the file to the downloads folder under <paramref name="fileName"/> (or a numbered name if it is
    /// taken) and returns the name it got.
    /// </summary>
    Task<string> SaveToDownloadsAsync(string filePath, string fileName, CancellationToken cancellationToken = default);
}
