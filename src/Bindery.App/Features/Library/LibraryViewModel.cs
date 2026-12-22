using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Bindery.App.Features.Library;

/// <summary>
/// State of the library screen. Books are loaded once the data model exists (issues #3 and #14).
/// </summary>
public sealed class LibraryViewModel : ObservableObject
{
    public ObservableCollection<BookListItem> Books { get; } = [];
}
