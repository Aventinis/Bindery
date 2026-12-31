using System.Collections.ObjectModel;
using Bindery.App.Controls;
using Bindery.Core.Ocr;
using Bindery.Core.Text;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Bindery.App.Features.Review;

/// <summary>
/// The marked words of the page under review (<see cref="WordMarks"/>): the uncertain ones listed to tap, and the
/// frames of all marks over the page's image – the chosen word drawn bolder.
/// </summary>
public sealed partial class ReviewWordMarks : ObservableObject
{
    private static readonly Color _suggestionColor = Color.FromArgb("#C0392B");
    private static readonly Color _uncertainColor = Color.FromArgb("#E67E22");

    private IReadOnlyList<WordMark> _marks = [];
    private Guid? _pageId;
    private string? _selected;

    /// <summary>The words text recognition read with low confidence that still stand in the text.</summary>
    public ObservableCollection<WordMark> Uncertain { get; } = [];

    [ObservableProperty]
    public partial bool HasUncertain { get; private set; }

    /// <summary>The frames over the image, in pixels of <see cref="ImageSize"/>.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<ImageMark> ImageMarks { get; private set; } = [];

    /// <summary>The size of the image the recognized word positions refer to.</summary>
    [ObservableProperty]
    public partial Size ImageSize { get; private set; }

    /// <summary>Finds the marks of the page for the text in the editor; a page that is not editable has none.</summary>
    public void Update(PageReview? review, IReadOnlyList<WordSuggestion> suggestions, string text, bool isEditable)
    {
        if (review?.Page.Id != _pageId)
        {
            _pageId = review?.Page.Id;
            _selected = null;
        }

        _marks = review is not null && isEditable ? WordMarks.Find(review, suggestions, text) : [];

        if (_marks.All(mark => mark.Word != _selected))
        {
            _selected = null;
        }

        var size = review?.Words?.ImageSize;
        ImageSize = size is { } pixels ? new Size(pixels.Width, pixels.Height) : Size.Zero;
        ShowUncertain();
        ShowFrames();
    }

    /// <summary>Chooses the marked <paramref name="word"/>; returns its mark, or <see langword="null"/> if it is not marked.</summary>
    public WordMark? Select(string word)
    {
        var mark = _marks.FirstOrDefault(item => item.Word == word);

        _selected = mark?.Word;
        ShowFrames();

        return mark;
    }

    private void ShowUncertain()
    {
        var uncertain = _marks.Where(mark => mark.Kind == WordMarkKind.Uncertain).ToList();

        if (uncertain.SequenceEqual(Uncertain))
        {
            return;
        }

        Uncertain.Clear();

        foreach (var mark in uncertain)
        {
            Uncertain.Add(mark);
        }

        HasUncertain = Uncertain.Count > 0;
    }

    private void ShowFrames()
    {
        ImageMarks = _marks
            .SelectMany(mark => mark.Boxes.Select(box => Frame(mark, box)))
            .ToList();
    }

    private ImageMark Frame(WordMark mark, OcrBoundingBox box)
    {
        var color = mark.Kind == WordMarkKind.Suggestion ? _suggestionColor : _uncertainColor;

        return new ImageMark(new Rect(box.Left, box.Top, box.Width, box.Height), color, mark.Word == _selected);
    }
}
