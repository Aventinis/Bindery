namespace Bindery.Text.ReadingOrder;

/// <summary>A line of a page in reading order, joined from one or more pieces.</summary>
/// <param name="Text">The text of its pieces, left to right.</param>
/// <param name="Bounds">
/// The rectangle around its pieces. A row beside a drop cap starts where the drop cap starts: it lines up
/// with the column, it is not indented.
/// </param>
/// <param name="WordHeight">The median word height of its pieces.</param>
internal sealed record ArrangedRow(string Text, PieceBox Bounds, double WordHeight);
