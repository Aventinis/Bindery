namespace Bindery.Core.Text;

/// <summary>
/// Lets the user check and correct the text of one page. Saved text counts as the user's
/// (<see cref="Models.PageTextSource.UserEdited"/>): recognition never overwrites it, and the book text uses it
/// instead of the layout.
/// </summary>
public interface IPageReviewService
{
    /// <summary>Returns the page with the text to edit.</summary>
    /// <exception cref="Storage.EntityNotFoundException">The page does not exist.</exception>
    Task<PageReview> LoadAsync(Guid pageId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves <paramref name="text"/> as the user's text of the page, keeping the recognition's confidence. A text
    /// that does not differ from the one <see cref="LoadAsync"/> returns (apart from line endings and spaces at
    /// the ends of lines) is not saved.
    /// </summary>
    /// <returns>Whether the text was saved.</returns>
    /// <exception cref="Storage.EntityNotFoundException">The page does not exist.</exception>
    Task<bool> SaveAsync(Guid pageId, string text, CancellationToken cancellationToken = default);

    /// <summary>
    /// Throws the user's text away and restores the recognized text from the stored layout, without running the
    /// recognition again. Returns the page as <see cref="LoadAsync"/> does afterwards.
    /// </summary>
    /// <exception cref="Storage.EntityNotFoundException">The page does not exist.</exception>
    /// <exception cref="InvalidOperationException">The page has no stored layout (<see cref="PageReview.CanRevert"/>).</exception>
    Task<PageReview> RevertAsync(Guid pageId, CancellationToken cancellationToken = default);
}
