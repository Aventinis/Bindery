using System.Collections.ObjectModel;
using Bindery.App.Features.Shared;
using Bindery.App.Resources.Strings;
using Bindery.Core.Processing;
using Bindery.Core.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;

namespace Bindery.App.Features.Library;

/// <summary>
/// State of the library screen: the stored books with their processing status, reloaded whenever the page
/// appears and updated while pages are processed.
/// </summary>
public sealed partial class LibraryViewModel(
    IBookRepository bookRepository,
    IBookProcessingService processing,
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
    /// Creates a book with <paramref name="title"/> (or a default title if it is empty) and returns its id.
    /// </summary>
    public async Task<Guid> CreateBookAsync(string? title, CancellationToken cancellationToken = default)
    {
        var effectiveTitle = string.IsNullOrWhiteSpace(title)
            ? AppResources.LibraryNewBookDefaultTitle
            : title.Trim();
        var book = await bookRepository.CreateAsync(effectiveTitle, cancellationToken);

        return book.Id;
    }

    [RelayCommand]
    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            var books = await bookRepository.GetAllAsync(cancellationToken);
            Books.Clear();

            foreach (var book in books)
            {
                Books.Add(new BookListItem(book.Id, book.Title));
            }

            foreach (var item in Books.ToList())
            {
                await UpdateStatusAsync(item, cancellationToken);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Loading the library failed.");
        }
    }

    private async Task UpdateStatusAsync(BookListItem item, CancellationToken cancellationToken)
    {
        var progress = await processing.GetProgressAsync(item.Id, cancellationToken);
        item.StatusText = ProcessingStatusText.Describe(progress);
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
            await UpdateStatusAsync(item, CancellationToken.None);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Updating the status of book {BookId} failed.", bookId);
        }
    }
}
