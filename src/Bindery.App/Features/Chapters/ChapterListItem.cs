using Bindery.Core.Models;

namespace Bindery.App.Features.Chapters;

/// <summary>
/// A chapter in the chapter list: its title, where it starts and whether it is only a suggestion.
/// </summary>
public sealed record ChapterListItem(Chapter Chapter, string PlaceText)
{
    public string Title => Chapter.Title;

    public bool IsSuggested => Chapter.Source == ChapterSource.Suggested;
}
