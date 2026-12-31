using Bindery.Text.ReadingOrder;

namespace Bindery.Text.Contents;

/// <summary>A line of a contents page that ends in a page number set apart from its title.</summary>
/// <param name="Title">The words of the title, from the same line or from the line level with the number.</param>
/// <param name="Number">The page number as recognized, e.g. <c>l7</c> or <c>xii</c>.</param>
/// <param name="NumberBox">Where the number stands on the page.</param>
internal sealed record ContentsLine(string Title, string Number, PieceBox NumberBox);
