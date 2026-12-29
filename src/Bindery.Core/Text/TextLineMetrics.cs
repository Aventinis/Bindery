namespace Bindery.Core.Text;

/// <summary>
/// Where a line sits in its text column, measured in typical line heights of its page (the median word
/// height), so that the values compare across pages photographed at different sizes.
/// </summary>
/// <param name="Indent">How far the line starts right of the column's left edge.</param>
/// <param name="RightGap">How far the line ends left of the column's right edge.</param>
/// <param name="GapBefore">The free space between this line and the line above it; 0 for the first line of a page.</param>
/// <param name="Height">The line's word height relative to the typical one: 1 for body text, more for headings.</param>
/// <param name="CentreOffset">How far the line's middle lies right (positive) or left of the column's middle.</param>
public sealed record TextLineMetrics(double Indent, double RightGap, double GapBefore, double Height, double CentreOffset);
