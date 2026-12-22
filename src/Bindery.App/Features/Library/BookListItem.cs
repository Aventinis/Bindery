namespace Bindery.App.Features.Library;

/// <summary>
/// A book as shown in the library list.
/// </summary>
public sealed record BookListItem(Guid Id, string Title);
