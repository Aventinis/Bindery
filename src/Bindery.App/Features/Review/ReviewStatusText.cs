using Bindery.App.Features.Pages;
using Bindery.App.Resources.Strings;
using Bindery.Core.Models;
using Bindery.Core.Text;

namespace Bindery.App.Features.Review;

/// <summary>
/// What the review screen says about a page: how its text came about and whether it is part of the book text.
/// </summary>
public static class ReviewStatusText
{
    /// <summary>"Recognized with 64 % confidence – uncertain", "Edited by you", "Text is being recognized …".</summary>
    public static string Of(PageReview review)
    {
        ArgumentNullException.ThrowIfNull(review);

        if (review.IsEdited)
        {
            return AppResources.ReviewEdited;
        }

        if (!ReviewEditing.IsDone(review.Page))
        {
            return AppResources.ReviewRecognizing;
        }

        if (review.Source is null)
        {
            return review.Page.ProcessingState == PageProcessingState.Failed
                ? AppResources.ReviewFailed
                : AppResources.ReviewNoText;
        }

        if (review.Confidence is not { } confidence)
        {
            return review.Text.Length == 0 ? AppResources.ReviewNoText : AppResources.ReviewRecognized;
        }

        var format = review.IsUncertain ? AppResources.ReviewUncertainFormat : AppResources.ReviewConfidenceFormat;

        return string.Format(AppResources.Culture, format, confidence);
    }

    /// <summary>"Illustration – not part of the book text", or <see langword="null"/> for a page of the book text.</summary>
    public static string? Role(Core.Models.Page page)
    {
        ArgumentNullException.ThrowIfNull(page);

        return page.Role.IsBookText()
            ? null
            : string.Format(AppResources.Culture, AppResources.ReviewNotBookTextFormat, PageRoleNames.Name(page.Role));
    }
}
