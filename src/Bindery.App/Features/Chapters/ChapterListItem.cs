using Bindery.Core.Models;

namespace Bindery.App.Features.Chapters;

/// <summary>
/// A chapter in the chapter list: its title, where it starts, whether it is a part or stands below one, and whether
/// it is only a suggestion.
/// </summary>
/// <param name="Chapter">The stored chapter.</param>
/// <param name="PlaceText">Where it starts, e.g. "Photo 12 · left".</param>
/// <param name="IsNested">Whether it is a chapter after a part, which the table of contents lists below that part.</param>
public sealed record ChapterListItem(Chapter Chapter, string PlaceText, bool IsNested = false)
{
    /// <summary>How far a chapter below a part is indented.</summary>
    private const double NestedIndent = 24;

    public string Title => Chapter.Title;

    public bool IsSuggested => Chapter.Source == ChapterSource.Suggested;

    public bool IsPart => Chapter.Level == ChapterLevel.Part;

    public Thickness Padding => new(IsNested ? 16 + NestedIndent : 16, 10, 16, 10);
}
