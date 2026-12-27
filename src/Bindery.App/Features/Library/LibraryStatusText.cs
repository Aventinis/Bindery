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

    public static string Describe(int captureCount, BookProcessingProgress progress, bool hasExport)
    {
        ArgumentNullException.ThrowIfNull(progress);

        if (captureCount == 0)
        {
            return AppResources.LibraryNoPhotos;
        }

        var photos = captureCount == 1
            ? AppResources.LibraryOnePhoto
            : string.Format(AppResources.Culture, AppResources.LibraryPhotosFormat, captureCount);
        var parts = new List<string> { photos };
        var processing = ProcessingStatusText.Describe(progress);

        if (processing.Length > 0)
        {
            parts.Add(processing);
        }

        if (hasExport)
        {
            parts.Add(AppResources.LibraryExported);
        }

        return string.Join(Separator, parts);
    }
}
