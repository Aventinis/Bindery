namespace Bindery.Core.Text;

/// <summary>
/// Turns the lines of a book's pages into running text: removes page numbers and recurring headers and
/// footers, joins lines into paragraphs – also across page boundaries – and resolves end-of-line
/// hyphenation while keeping real hyphens. In doubt a line stays in the text: nothing printed as book text
/// is ever dropped.
/// </summary>
public interface IBookTextComposer
{
    /// <summary>
    /// Composes the text of <paramref name="pages"/>, given in reading order. Pages that are not book text
    /// (see <c>PageRoleExtensions.IsBookText</c>) must be left out by the caller.
    /// </summary>
    BookText Compose(IReadOnlyList<PageLines> pages);
}
