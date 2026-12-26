using Bindery.App.Resources.Strings;
using Bindery.Core.Models;
using Page = Bindery.Core.Models.Page;

namespace Bindery.App.Features.Shared;

/// <summary>
/// Where a page is in the book, as the user sees it in the page overview: "Photo 12 · left".
/// </summary>
public sealed class PagePlaces
{
    private readonly Dictionary<Guid, string> _places;

    private PagePlaces(Dictionary<Guid, string> places)
    {
        _places = places;
    }

    /// <summary>Labels the pages of a book from its captures (in reading order) and pages.</summary>
    public static PagePlaces From(IReadOnlyList<ScanCapture> captures, IReadOnlyList<Page> pages)
    {
        ArgumentNullException.ThrowIfNull(captures);
        ArgumentNullException.ThrowIfNull(pages);

        var numbers = new Dictionary<Guid, int>(captures.Count);

        for (var index = 0; index < captures.Count; index++)
        {
            numbers[captures[index].Id] = index + 1;
        }

        var places = new Dictionary<Guid, string>(pages.Count);

        foreach (var page in pages)
        {
            if (numbers.TryGetValue(page.CaptureId, out var number))
            {
                places[page.Id] = Describe(number, page.Side);
            }
        }

        return new PagePlaces(places);
    }

    /// <summary>"Photo 12", "Photo 12 · left" or "Photo 12 · right".</summary>
    public static string Describe(int photoNumber, PageSide side)
    {
        var format = side switch
        {
            PageSide.Left => AppResources.PagePlaceLeftFormat,
            PageSide.Right => AppResources.PagePlaceRightFormat,
            _ => AppResources.PagePlaceFormat,
        };

        return string.Format(AppResources.Culture, format, photoNumber);
    }

    /// <summary>The label of a page, or an empty string for a page that is not known.</summary>
    public string Of(Guid pageId)
    {
        return _places.GetValueOrDefault(pageId, string.Empty);
    }
}
