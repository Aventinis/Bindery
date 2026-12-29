using Bindery.App.Features.Shared;
using Bindery.App.Resources.Strings;
using Bindery.Core.Processing;

namespace Bindery.App.Features.Library;

/// <summary>
/// The status line of a book in the library: photos, text recognition and whether an e-book was exported.
/// </summary>
public static class LibraryStatusText
{
    private const string Separator = " · ";

    public static string Describe(int captureCount, BookProcessingProgress progress, bool hasExport, double? readingProgress = null)
    {
        ArgumentNullException.ThrowIfNull(progress);

        var photos = captureCount switch
        {
            0 => AppResources.LibraryNoPhotos,
            1 => AppResources.LibraryOnePhoto,
            _ => string.Format(AppResources.Culture, AppResources.LibraryPhotosFormat, captureCount),
        };
        var parts = new List<string> { photos };
        var processing = ProcessingStatusText.Describe(progress);

        if (processing.Length > 0)
        {
            parts.Add(processing);
        }

        if (readingProgress is { } read)
        {
            parts.Add(string.Format(AppResources.Culture, AppResources.LibraryReadingFormat, (int)Math.Floor(read * 100)));
        }
        else if (hasExport)
        {
            parts.Add(AppResources.LibraryExported);
        }

        return string.Join(Separator, parts);
    }
}
