using Bindery.Core.Text;
using Bindery.Pipeline.Pictures;

namespace Bindery.Pipeline.Text;

/// <summary>
/// Places the pictures within text pages (#92) in the book text, each at the position the composition gave it
/// (<see cref="BookPicture.Position"/>): after the last paragraph that begins above it, so a paragraph that runs on
/// past the picture stays whole. A picture across a double page (#102) is placed once, at the place of its left half;
/// its right half is left out.
/// </summary>
internal static class PicturePlacement
{
    /// <summary>
    /// Returns <paramref name="text"/> with one <see cref="TextParagraphKind.Illustration"/> paragraph per picture
    /// of <see cref="BookText.Pictures"/>, which it no longer lists; the removed lines stay as they are. The right half
    /// of each of <paramref name="spreads"/> is left out when its left half is placed.
    /// </summary>
    public static BookText Insert(BookText text, IEnumerable<PictureSpread> spreads)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(spreads);

        if (text.Pictures.Count == 0)
        {
            return text;
        }

        var rightHalves = RightHalvesOfPlaced(text.Pictures, spreads);
        var pictures = text.Pictures
            .Where(picture => !rightHalves.Contains(picture.PictureId))
            .OrderBy(picture => picture.Position)
            .ToList();
        var paragraphs = new List<TextParagraph>(text.Paragraphs.Count + pictures.Count);
        var next = 0;

        for (var index = 0; index < text.Paragraphs.Count; index++)
        {
            for (; next < pictures.Count && pictures[next].Position <= index; next++)
            {
                paragraphs.Add(Picture(pictures[next]));
            }

            paragraphs.Add(text.Paragraphs[index]);
        }

        for (; next < pictures.Count; next++)
        {
            paragraphs.Add(Picture(pictures[next]));
        }

        return text with { Paragraphs = paragraphs, Pictures = [] };
    }

    /// <summary>The right halves of the spreads whose left half is among <paramref name="pictures"/>.</summary>
    private static HashSet<Guid> RightHalvesOfPlaced(IReadOnlyList<BookPicture> pictures, IEnumerable<PictureSpread> spreads)
    {
        var placed = pictures.Select(picture => picture.PictureId).ToHashSet();

        return spreads
            .Where(spread => placed.Contains(spread.Left.Id))
            .Select(spread => spread.Right.Id)
            .ToHashSet();
    }

    private static TextParagraph Picture(BookPicture picture)
    {
        return new TextParagraph(picture.PageId, string.Empty, TextParagraphKind.Illustration, PictureId: picture.PictureId);
    }
}
