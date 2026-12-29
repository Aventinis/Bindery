using Bindery.Core.Models;

namespace Bindery.Core.Text;

/// <summary>
/// The text of a stored book together with its chapters.
/// </summary>
/// <param name="Text">The book text, composed from the pages that are processed.</param>
/// <param name="PageOrder">The ids of all pages of the book in reading order, also those that are not book text.</param>
/// <param name="Chapters">The chapters in reading order, with the current suggestions.</param>
public sealed record BookOutline(BookText Text, IReadOnlyList<Guid> PageOrder, IReadOnlyList<Chapter> Chapters);
