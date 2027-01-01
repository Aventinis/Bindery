using Bindery.Core.Library;
using Bindery.Core.Processing;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Bindery.App.Features.Library;

/// <summary>
/// A book as shown in the library list: cover preview, title, author and a status line that updates while its
/// pages are processed.
/// </summary>
public sealed partial class BookListItem(Guid id) : ObservableObject
{
    private int _captureCount;
    private double? _readingProgress;
    private bool _isExportOutdated;

    public Guid Id { get; } = id;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Initial))]
    public partial string Title { get; private set; } = string.Empty;

    /// <summary>First letter of the title, shown while there is no cover preview.</summary>
    public string Initial => Title.Length > 0 ? Title[..1].ToUpperInvariant() : string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasAuthor))]
    public partial string? Author { get; private set; }

    public bool HasAuthor => !string.IsNullOrEmpty(Author);

    [ObservableProperty]
    public partial string StatusText { get; private set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCover))]
    public partial string? CoverPath { get; set; }

    public bool HasCover => CoverPath is not null;

    /// <summary>Whether the book has photos; without them, opening it starts scanning.</summary>
    public bool HasCaptures => _captureCount > 0;

    /// <summary>Whether an e-book was exported; then opening the book starts reading.</summary>
    public bool HasExport { get; private set; }

    /// <summary>Takes over the stored state of the book.</summary>
    public void Update(LibraryBook book)
    {
        ArgumentNullException.ThrowIfNull(book);

        Title = book.Book.Title;
        Author = book.Book.Author;
        _captureCount = book.CaptureCount;
        HasExport = book.HasExport;
        _readingProgress = book.ReadingProgress;
        _isExportOutdated = book.IsExportOutdated;
        UpdateProgress(book.Progress);
    }

    /// <summary>Shows new processing progress, keeping the photo count and export state.</summary>
    public void UpdateProgress(BookProcessingProgress progress)
    {
        StatusText = LibraryStatusText.Describe(_captureCount, progress, HasExport, _readingProgress, _isExportOutdated);
    }
}
