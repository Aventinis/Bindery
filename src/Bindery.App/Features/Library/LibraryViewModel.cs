using System.Collections.ObjectModel;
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
                Books.Add(new BookListItem(book.Title));
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Loading the library failed.");
        }
    }
}
