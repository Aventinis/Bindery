using Bindery.Core.Models;

namespace Bindery.Pipeline.Capturing;

/// <summary>
/// What the user decided about one page.
/// </summary>
/// <param name="Side">The side of the page in its capture.</param>
/// <param name="Role">The role the user chose, or <see langword="null"/> if the role is only a suggestion.</param>
/// <param name="IsCover">Whether the page is the book's chosen cover.</param>
/// <param name="Chapters">The chapters the user chose that start on the page.</param>
internal sealed record PageDecisions(PageSide Side, PageRole? Role, bool IsCover, IReadOnlyList<Chapter> Chapters)
{
    public bool IsEmpty => Role is null && !IsCover && Chapters.Count == 0;
}
