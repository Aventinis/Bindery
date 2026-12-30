using System.Collections.ObjectModel;
using Bindery.Core.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.Logging;

namespace Bindery.App.Features.Review;

/// <summary>
/// The probably misread words of the book in the review (<see cref="IWordSuggestionService"/>): computed once in
/// the background when the review opens, shown for the current page as long as its text still contains the word.
/// </summary>
public sealed partial class ReviewWordSuggestions(
    IWordSuggestionService service,
    ILogger<ReviewWordSuggestions> logger) : ObservableObject
{
    private Dictionary<Guid, List<WordSuggestion>> _byPage = [];
    private CancellationTokenSource? _load;

    /// <summary>The suggestions for the page shown whose word is still in its text.</summary>
    public ObservableCollection<WordSuggestion> Visible { get; } = [];

    [ObservableProperty]
    public partial bool HasVisible { get; private set; }

    /// <summary>
    /// Computes the suggestions for the book; a newer call or <see cref="Cancel"/> stops an older one. Errors are
    /// logged: the review works without suggestions.
    /// </summary>
    /// <returns>Whether the suggestions were loaded.</returns>
    public async Task<bool> LoadAsync(Guid bookId)
    {
        Cancel();
        var load = new CancellationTokenSource();
        _load = load;

        try
        {
            var pages = await Task.Run(() => service.SuggestAsync(bookId, load.Token), load.Token);

            if (load.IsCancellationRequested)
            {
                return false;
            }

            _byPage = pages.ToDictionary(page => page.PageId, page => page.Suggestions.ToList());

            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Finding misread words of book {BookId} failed.", bookId);

            return false;
        }
    }

    public void Cancel()
    {
        _load?.Cancel();
        _load?.Dispose();
        _load = null;
    }

    /// <summary>Shows the suggestions for <paramref name="pageId"/> whose word is still in <paramref name="text"/>.</summary>
    public void Show(Guid? pageId, string text, bool isEditable)
    {
        var suggestions = isEditable && pageId is { } id && _byPage.TryGetValue(id, out var list)
            ? list.Where(suggestion => suggestion.IsIn(text)).ToList()
            : [];

        if (suggestions.SequenceEqual(Visible))
        {
            return;
        }

        Visible.Clear();

        foreach (var suggestion in suggestions)
        {
            Visible.Add(suggestion);
        }

        HasVisible = Visible.Count > 0;
    }

    /// <summary>The suggestions for the page that the user has not dealt with.</summary>
    public IReadOnlyList<WordSuggestion> ForPage(Guid? pageId)
    {
        return pageId is { } id && _byPage.TryGetValue(id, out var list) ? list : [];
    }

    /// <summary>Whether the page has suggestions the user has not dealt with.</summary>
    public bool Has(Guid pageId)
    {
        return _byPage.ContainsKey(pageId);
    }

    /// <summary>The user saved the page: its text counts as checked, so it has no suggestions any more.</summary>
    public void Forget(Guid pageId)
    {
        _byPage.Remove(pageId);
    }

    /// <summary>Keeps the word as it is on every page of the book and stores that decision.</summary>
    public async Task KeepAsync(Guid bookId, WordSuggestion suggestion)
    {
        ArgumentNullException.ThrowIfNull(suggestion);

        await service.DismissAsync(bookId, suggestion.Word, CancellationToken.None);

        foreach (var (pageId, list) in _byPage.ToList())
        {
            list.RemoveAll(item => string.Equals(item.Word, suggestion.Word, StringComparison.OrdinalIgnoreCase));

            if (list.Count == 0)
            {
                _byPage.Remove(pageId);
            }
        }
    }
}
