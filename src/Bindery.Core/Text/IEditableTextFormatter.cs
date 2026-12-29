namespace Bindery.Core.Text;

/// <summary>
/// Writes the lines of a page as the text the user edits: line by line as printed, paragraphs separated by a
/// blank line and heading lines marked with "# ". <see cref="IPageLineExtractor.FromText"/> reads it back with
/// the same paragraphs and headings, so correcting a typo does not lose them.
/// </summary>
public interface IEditableTextFormatter
{
    /// <summary>The editable text of <paramref name="page"/>; empty for a page without lines.</summary>
    string Format(PageLines page);
}
