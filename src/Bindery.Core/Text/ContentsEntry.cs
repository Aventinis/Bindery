namespace Bindery.Core.Text;

/// <summary>
/// An entry of the printed table of contents: a title and the page number printed beside it.
/// </summary>
/// <param name="Title">The title as printed in the contents, without dot leaders.</param>
/// <param name="PageNumber">The printed page number, as recognized – a lost digit is not restored here.</param>
public sealed record ContentsEntry(string Title, int PageNumber);
