using Bindery.Core.Models;
using Page = Bindery.Core.Models.Page;

namespace Bindery.App.Features.Review;

/// <summary>When the text of a page can be edited.</summary>
public static class ReviewEditing
{
    /// <summary>
    /// Whether the page's recognition is over – completed, or failed so that the user can type the text. While a
    /// page waits for or is in recognition its text is shown read-only.
    /// </summary>
    public static bool IsDone(Page page)
    {
        ArgumentNullException.ThrowIfNull(page);

        return page.ProcessingState is PageProcessingState.Completed or PageProcessingState.Failed;
    }
}
