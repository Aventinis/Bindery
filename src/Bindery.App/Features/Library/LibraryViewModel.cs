using System.Collections.ObjectModel;
using Bindery.App.Resources.Strings;
using Bindery.Core.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;

namespace Bindery.App.Features.Library;

/// <summary>
/// State of the library screen: the stored books, reloaded whenever the page appears.
/// </summary>
public sealed partial class LibraryViewModel(
    IBookRepository bookRepository,
    ILogger<LibraryViewModel> logger) : ObservableObject
{
    public ObservableCollection<BookListItem> Books { get; } = [];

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
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Loading the library failed.");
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
        var book = await bookRepository.CreateAsync(effectiveTitle, cancellationToken);

        return book.Id;
    }
}
