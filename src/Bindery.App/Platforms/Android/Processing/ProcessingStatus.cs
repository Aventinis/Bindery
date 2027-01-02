namespace Bindery.App.Processing;

/// <summary>What the processing notification shows: the book in progress and how far its recognition is.</summary>
/// <param name="BookTitle">Title of the book whose page was processed last, if it is known.</param>
/// <param name="Completed">Recognized pages of that book.</param>
/// <param name="Total">All pages of that book.</param>
internal sealed record ProcessingStatus(string? BookTitle, int Completed, int Total);
