using CommunityToolkit.Mvvm.ComponentModel;

namespace Bindery.App.Features.Library;

/// <summary>
/// A book as shown in the library list, with its processing status that updates while pages are processed.
/// </summary>
public sealed partial class BookListItem(Guid id, string title) : ObservableObject
{
    public Guid Id { get; } = id;

    public string Title { get; } = title;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasStatus))]
    public partial string StatusText { get; set; } = string.Empty;

    public bool HasStatus => StatusText.Length > 0;
}
