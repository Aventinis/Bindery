using System.Collections.ObjectModel;
using Bindery.App.Resources.Strings;
using Bindery.Core.Library;
using Bindery.Core.Processing;
using Bindery.Core.Scanning;
using Bindery.Core.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;

namespace Bindery.App.Features.Library;

/// <summary>
/// State of the library screen: the stored books with cover, author and status, reloaded whenever the page
/// appears and updated while pages are processed. Storage and image work run off the UI thread; only the list
/// changes on it.
/// </summary>
public sealed partial class LibraryViewModel(
    IBookRepository bookRepository,
    ILibraryService library,
    IBookCoverThumbnails covers,
    IBookProcessingService processing,
    IScanSessionRecovery scanSessions,
    ILogger<LibraryViewModel> logger) : ObservableObject
{
    public ObservableCollection<BookListItem> Books { get; } = [];

    /// <summary>Follows the processing progress until <see cref="StopWatching"/>.</summary>
    public void StartWatching()
    {
        processing.ProgressChanged += OnProgressChanged;
    }

    public void StopWatching()
    {
        processing.ProgressChanged -= OnProgressChanged;
    }

    /// <summary>
    /// The scan session that was open when the app was ended, once per app start; <see langword="null"/> if there is
    /// none or reading it failed (the offer is a convenience, never worth an error).
    /// </summary>
    public async Task<InterruptedScanSession?> TakeInterruptedScanAsync()
    {
        try
        {
            return await Task.Run(() => scanSessions.TakeInterruptedAsync());
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Reading the interrupted scan session failed.");
            return null;
        }
    }

    /// <summary>
    /// Creates a book with <paramref name="title"/> (or a default title if it is empty) and returns its id.
    /// </summary>
    public async Task<Guid> CreateBookAsync(string? title, CancellationToken cancellationToken = default)
    {
        var effectiveTitle = string.IsNullOrWhiteSpace(title)
            ? AppResources.LibraryNewBookDefaultTitle
            : title.Trim();
        var book = await Task.Run(() => bookRepository.CreateAsync(effectiveTitle, cancellationToken), cancellationToken);

        return book.Id;
    }

    /// <summary>Gives a book a new title; an empty title changes nothing.</summary>
    public async Task RenameAsync(BookListItem item, string? title)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (string.IsNullOrWhiteSpace(title))
        {
            return;
        }

        await Task.Run(() => library.RenameAsync(item.Id, title));
        await LoadAsync(CancellationToken.None);
    }

    /// <summary>Deletes a book with everything that belongs to it.</summary>
    public async Task DeleteAsync(BookListItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        await Task.Run(() => library.DeleteAsync(item.Id));
        Books.Remove(item);
    }

    [RelayCommand]
    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            var books = await Task.Run(() => library.GetBooksAsync(cancellationToken), cancellationToken);
            Show(books);

            foreach (var item in Books.ToList())
            {
                item.CoverPath = await Task.Run(() => covers.GetAsync(item.Id, cancellationToken), cancellationToken);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Loading the library failed.");
        }
    }

    /// <summary>Updates the list in place, so covers already shown do not flicker.</summary>
    private void Show(IReadOnlyList<LibraryBook> books)
    {
        var existing = Books.ToDictionary(item => item.Id);
        var items = new List<BookListItem>(books.Count);

        foreach (var book in books)
        {
            var item = existing.GetValueOrDefault(book.Book.Id) ?? new BookListItem(book.Book.Id);
            item.Update(book);
            items.Add(item);
        }

        if (items.SequenceEqual(Books))
        {
            return;
        }

        Books.Clear();

        foreach (var item in items)
        {
            Books.Add(item);
        }
    }

    private void OnProgressChanged(object? sender, Guid bookId)
    {
        MainThread.BeginInvokeOnMainThread(() => RefreshBook(bookId));
    }

    private async void RefreshBook(Guid bookId)
    {
        if (Books.FirstOrDefault(book => book.Id == bookId) is not { } item)
        {
            return;
        }

        try
        {
            var progress = await Task.Run(() => processing.GetProgressAsync(bookId));
            item.UpdateProgress(progress);

            // Splitting a photo turns its whole preview into the cover page's half.
            item.CoverPath = await Task.Run(() => covers.GetAsync(bookId));
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Updating the status of book {BookId} failed.", bookId);
        }
    }
}
