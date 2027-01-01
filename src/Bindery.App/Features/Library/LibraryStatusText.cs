using Bindery.App.Features.Shared;
using Bindery.App.Resources.Strings;
using Bindery.Core.Export;
using Bindery.Core.Processing;

namespace Bindery.App.Features.Library;

/// <summary>
/// The status line of a book in the library: photos, text recognition, how far it was read and whether an e-book was
/// exported, no longer matches the book or could be made better by this app version.
/// </summary>
public static class LibraryStatusText
{
    private const string Separator = " · ";

    public static string Describe(
        int captureCount,
        BookProcessingProgress progress,
        EbookState ebook,
        double? readingProgress = null)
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

        if (EbookText(ebook, readingProgress) is { } ebookText)
        {
            parts.Add(ebookText);
        }

        return string.Join(Separator, parts);
    }

    /// <summary>What the line says about the e-book; that it exists goes without saying once the book is read.</summary>
    private static string? EbookText(EbookState ebook, double? readingProgress)
    {
        return ebook switch
        {
            EbookState.Outdated => AppResources.LibraryExportOutdated,
            EbookState.Improvable => AppResources.LibraryExportImprovable,
            EbookState.Current when readingProgress is null => AppResources.LibraryExported,
            _ => null,
        };
    }
}
