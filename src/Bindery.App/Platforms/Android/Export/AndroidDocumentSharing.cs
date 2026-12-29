using Android.Content;
using Android.Provider;
using Bindery.Core.Export;

namespace Bindery.App.Export;

/// <summary>
/// Shares files through the Android share sheet and saves them to the downloads folder through the media store,
/// which needs no storage permission from Android 10 on.
/// </summary>
internal sealed class AndroidDocumentSharing : IDocumentSharing
{
    private const string EpubMimeType = "application/epub+zip";

    public async Task ShareAsync(string filePath, string fileName, string title, CancellationToken cancellationToken = default)
    {
        // The receiving app sees the file's name, so the e-book is shared as a copy named after the book.
        var directory = Path.Combine(FileSystem.CacheDirectory, "share");

        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }

        Directory.CreateDirectory(directory);
        var copy = Path.Combine(directory, fileName);
        File.Copy(filePath, copy);

        var request = new ShareFileRequest { Title = title, File = new ShareFile(copy, EpubMimeType) };
        await Share.Default.RequestAsync(request);
    }

    public async Task<string> SaveToDownloadsAsync(string filePath, string fileName, CancellationToken cancellationToken = default)
    {
        var resolver = Platform.AppContext.ContentResolver
            ?? throw new InvalidOperationException("No content resolver is available.");
        var collection = MediaStore.Downloads.ExternalContentUri
            ?? throw new InvalidOperationException("The downloads collection is not available.");

        var values = new ContentValues();
        values.Put(MediaStore.IMediaColumns.DisplayName, fileName);
        values.Put(MediaStore.IMediaColumns.MimeType, EpubMimeType);
        values.Put(MediaStore.IMediaColumns.RelativePath, Android.OS.Environment.DirectoryDownloads);
        values.Put(MediaStore.IMediaColumns.IsPending, 1);

        var uri = resolver.Insert(collection, values)
            ?? throw new IOException("The downloads folder refused the file.");

        try
        {
            await using (var source = File.OpenRead(filePath))
            await using (var target = resolver.OpenOutputStream(uri) ?? throw new IOException("The download cannot be written."))
            {
                await source.CopyToAsync(target, cancellationToken);
            }

            var done = new ContentValues();
            done.Put(MediaStore.IMediaColumns.IsPending, 0);
            resolver.Update(uri, done, null, null);
        }
        catch
        {
            resolver.Delete(uri, null, null);
            throw;
        }

        return StoredName(resolver, uri) ?? fileName;
    }

    /// <summary>The name the media store gave the file; it numbers a name that is taken.</summary>
    private static string? StoredName(ContentResolver resolver, Android.Net.Uri uri)
    {
        using var cursor = resolver.Query(uri, [MediaStore.IMediaColumns.DisplayName], null, null, null);

        return cursor is not null && cursor.MoveToFirst() ? cursor.GetString(0) : null;
    }
}
