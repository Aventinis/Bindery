using System.Diagnostics;
using System.Text.Json;
using Bindery.App.Features.Reader.Bridge;
using Bindery.App.Features.Reader.Settings;
using Bindery.App.Resources.Strings;
using Bindery.Core.Export;
using Bindery.Core.Reading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;

namespace Bindery.App.Features.Reader;

/// <summary>
/// State of the reader screen: opens the book's e-book once, serves its outline and files to the reader page,
/// stores the positions the page reports (one after the other, so the last one wins) and creates the e-book again
/// on request – offered in a bar while the e-book no longer matches the book. The page asks for the book on a background thread; storage work never runs on the UI thread. The
/// reading settings live in <see cref="Settings"/>.
/// </summary>
public sealed partial class ReaderViewModel(
    IReaderService reader,
    IEpubReader epubs,
    ReaderSettingsViewModel settings,
    ILogger<ReaderViewModel> logger) : ObservableObject, IQueryAttributable
{
    /// <summary>Query parameter carrying the id of the book.</summary>
    public const string BookIdParameter = "bookId";

    private readonly Lock _lock = new();
    private Task<ReaderBook>? _opening;
    private Task _saving = Task.CompletedTask;
    private long _openedAt;

    public Guid BookId { get; private set; }

    /// <summary>The reading settings and their panel.</summary>
    public ReaderSettingsViewModel Settings => settings;

    [ObservableProperty]
    public partial string BookTitle { get; private set; } = string.Empty;

    /// <summary>The e-book is being opened or created; the page shows a progress indicator.</summary>
    [ObservableProperty]
    public partial bool IsBusy { get; private set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    public partial string? ErrorMessage { get; private set; }

    public bool HasError => ErrorMessage is not null;

    /// <summary>
    /// The e-book does not contain the latest changes to the book, or this app version would make it better; the page
    /// offers to create it again until the reader does so or puts it off.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOutdated), nameof(OutdatedText))]
    public partial EbookState Ebook { get; private set; } = EbookState.Current;

    /// <summary>Whether the page offers to create the e-book again.</summary>
    public bool IsOutdated => Ebook is EbookState.Outdated or EbookState.Improvable;

    /// <summary>Why the e-book could be made again.</summary>
    public string OutdatedText => Ebook == EbookState.Improvable ? AppResources.ReaderImprovableHint : AppResources.ReaderOutdatedHint;

    /// <summary>Raised on the UI thread when the reader taps the middle of the page.</summary>
    public event EventHandler? MenuRequested;

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue(BookIdParameter, out var value) && Guid.TryParse(value?.ToString(), out var bookId))
        {
            BookId = bookId;
        }
    }

    /// <summary>The opened book; opens it (creating the e-book if needed) on the first call.</summary>
    public Task<ReaderBook> GetBookAsync()
    {
        lock (_lock)
        {
            if (_opening is null)
            {
                _openedAt = Stopwatch.GetTimestamp();
                _opening = OpenAsync();
            }

            return _opening;
        }
    }

    /// <summary>
    /// The table of contents with the paragraph each entry starts at; each label is distinct, and an entry below a
    /// part is indented (<see cref="TocLabels"/>).
    /// </summary>
    public async Task<IReadOnlyList<(string Label, int Paragraph)>> GetContentsAsync()
    {
        var book = await GetBookAsync();
        var contents = book.Outline.Contents;
        var labels = TocLabels.For(contents);

        return contents
            .Select((entry, index) => (labels[index], book.Outline.Sections[entry.SectionIndex].FirstParagraph))
            .ToList();
    }

    /// <summary>The outline with the position to continue at and the reading settings, as JSON for the reader page.</summary>
    public async Task<Stream?> GetOutlineJsonAsync()
    {
        var book = await GetBookAsync();
        var current = await settings.LoadAsync();
        var outline = ReaderOutlineMapper.ToJson(book, current);
        var json = JsonSerializer.SerializeToUtf8Bytes(outline, ReaderJsonContext.Default.ReaderOutlineJson);

        return new MemoryStream(json);
    }

    /// <summary>A file inside the e-book for the reader page; empty if the e-book has no such file.</summary>
    public async Task<Stream?> GetEntryAsync(string entryName)
    {
        var book = await GetBookAsync();
        var bytes = await epubs.ReadEntryAsync(book.FilePath, entryName);

        if (bytes is null)
        {
            logger.LogWarning("The reader asked for {Entry}, which the e-book does not have.", entryName);
        }

        return new MemoryStream(bytes ?? []);
    }

    /// <summary>Creates the e-book again from the current text; the page then reloads it.</summary>
    public async Task RecreateAsync()
    {
        IsBusy = true;
        ErrorMessage = null;

        try
        {
            await _saving;
            var book = await Task.Run(() => reader.RecreateAsync(BookId));

            lock (_lock)
            {
                _opening = Task.FromResult(book);
            }

            Ebook = book.Ebook;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Creating the e-book of {BookId} again failed.", BookId);
            ErrorMessage = AppResources.ReaderRecreateFailed;
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>Hides the offer to create an outdated e-book again until the screen is opened next time.</summary>
    [RelayCommand]
    private void DismissOutdated()
    {
        Ebook = EbookState.Current;
    }

    /// <summary>Handles a message from the reader page; called on the UI thread.</summary>
    public void OnMessage(string? json)
    {
        var message = Parse(json);

        switch (message?.Type)
        {
            case "ready":
                IsBusy = false;
                logger.LogInformation("The reader showed book {BookId} after {Elapsed} ms.", BookId, (int)Stopwatch.GetElapsedTime(_openedAt).TotalMilliseconds);
                break;
            case "position" when message.Paragraph is { } paragraph:
                Save(new ReadingPosition(BookId, paragraph, message.Offset ?? 0, Math.Clamp(message.Progress ?? 0, 0, 1)));
                break;
            case "menu":
                MenuRequested?.Invoke(this, EventArgs.Empty);
                break;
            case "error":
                logger.LogError("The reader page failed: {Message}", message.Message);
                IsBusy = false;
                ErrorMessage = AppResources.ReaderOpenFailed;
                break;
        }
    }

    private async Task<ReaderBook> OpenAsync()
    {
        try
        {
            var book = await Task.Run(() => reader.OpenAsync(BookId));
            MainThread.BeginInvokeOnMainThread(() => ShowOpened(book));

            return book;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Opening book {BookId} in the reader failed.", BookId);
            MainThread.BeginInvokeOnMainThread(ShowOpenFailed);

            lock (_lock)
            {
                // A later attempt (e.g. after returning to the screen) tries again.
                _opening = null;
            }

            throw;
        }
    }

    private void ShowOpened(ReaderBook book)
    {
        BookTitle = book.Outline.Title;
        Ebook = book.Ebook;
    }

    private void ShowOpenFailed()
    {
        IsBusy = false;
        ErrorMessage = AppResources.ReaderOpenFailed;
    }

    private void Save(ReadingPosition position)
    {
        _saving = SaveAfterAsync(_saving, position);
    }

    private async Task SaveAfterAsync(Task previous, ReadingPosition position)
    {
        await previous;

        try
        {
            await Task.Run(() => reader.SavePositionAsync(position));
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Saving the reading position of {BookId} failed.", BookId);
        }
    }

    private ReaderMessage? Parse(string? json)
    {
        if (string.IsNullOrEmpty(json))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize(json, ReaderJsonContext.Default.ReaderMessage);
        }
        catch (JsonException exception)
        {
            logger.LogWarning(exception, "The reader page sent an unreadable message.");
            return null;
        }
    }
}
