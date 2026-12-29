using Bindery.Core.Preparation;

namespace Bindery.App.Features.Review;

/// <summary>
/// The prepared image of the page under review, in the app's cache directory. Prepared images are transient:
/// only the one shown is kept, each under a new name (so the image control never shows a cached older one), and
/// <see cref="Clear"/> removes it, along with anything a killed app left behind.
/// </summary>
public sealed class ReviewImageCache(IPageImageService images)
{
    private readonly string _directory = Path.Combine(FileSystem.CacheDirectory, "review");
    private string? _current;

    /// <summary>
    /// Prepares the page as text recognition sees it and returns the path of the image; the previous image is
    /// deleted.
    /// </summary>
    public async Task<string> PrepareAsync(Guid pageId, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(_directory);

        var path = Path.Combine(_directory, $"{Guid.NewGuid():N}.jpg");
        var temporary = path + ".tmp";

        try
        {
            await using (var stream = File.Create(temporary))
            {
                await images.PrepareAsync(pageId, stream, options: null, cancellationToken);
            }

            File.Move(temporary, path);
        }
        catch
        {
            TryDelete(temporary);
            throw;
        }

        var previous = _current;
        _current = path;
        TryDelete(previous);

        return path;
    }

    /// <summary>Deletes every image of the review.</summary>
    public void Clear()
    {
        _current = null;

        if (!Directory.Exists(_directory))
        {
            return;
        }

        foreach (var file in Directory.EnumerateFiles(_directory))
        {
            TryDelete(file);
        }
    }

    private static void TryDelete(string? path)
    {
        if (path is null)
        {
            return;
        }

        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
            // A leftover in the cache directory; the next clear removes it.
        }
        catch (UnauthorizedAccessException)
        {
            // Same as above.
        }
    }
}
