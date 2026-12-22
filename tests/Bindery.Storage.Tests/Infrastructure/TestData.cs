using Bindery.Core.Models;

namespace Bindery.Storage.Tests.Infrastructure;

/// <summary>
/// Builders for test books and images.
/// </summary>
internal static class TestData
{
    /// <summary>A small stand-in for a JPEG image; <paramref name="marker"/> makes contents distinguishable.</summary>
    public static MemoryStream Image(byte marker = 1)
    {
        return new MemoryStream(Enumerable.Repeat(marker, 64).ToArray());
    }

    public static async Task<IReadOnlyList<ScanCapture>> AppendCapturesAsync(
        TestStorage storage,
        Guid bookId,
        int count,
        CancellationToken cancellationToken,
        CaptureMode mode = CaptureMode.DoublePage)
    {
        var captures = new List<ScanCapture>(count);

        for (var index = 0; index < count; index++)
        {
            using var image = Image();
            captures.Add(await storage.Captures.AppendAsync(bookId, mode, image, cancellationToken));
        }

        return captures;
    }

    /// <summary>Creates a book with one double-page capture split into a left and a right page.</summary>
    public static async Task<(Book Book, ScanCapture Capture, Page Left, Page Right)> CreateBookWithPagesAsync(
        TestStorage storage,
        CancellationToken cancellationToken,
        string title = "Test book")
    {
        var book = await storage.Books.CreateAsync(title, cancellationToken);
        var captures = await AppendCapturesAsync(storage, book.Id, 1, cancellationToken);
        var pages = await storage.Pages.SetPagesForCaptureAsync(
            captures[0].Id,
            [PageSide.Left, PageSide.Right],
            cancellationToken);

        return (book, captures[0], pages[0], pages[1]);
    }

    public static IReadOnlyList<Guid> Ids(IEnumerable<ScanCapture> captures)
    {
        return captures.Select(capture => capture.Id).ToList();
    }
}
