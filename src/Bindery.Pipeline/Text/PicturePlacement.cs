using Bindery.Core.Text;

namespace Bindery.Pipeline.Text;

/// <summary>
/// Places the pictures within text pages (#92) in the book text, each at the position the composition gave it
/// (<see cref="BookPicture.Position"/>): after the last paragraph that begins above it, so a paragraph that runs on
/// past the picture stays whole.
/// </summary>
internal static class PicturePlacement
{
    /// <summary>
    /// Returns <paramref name="text"/> with one <see cref="TextParagraphKind.Illustration"/> paragraph per picture
    /// of <see cref="BookText.Pictures"/>, which it no longer lists; the removed lines stay as they are.
    /// </summary>
    public static BookText Insert(BookText text)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (text.Pictures.Count == 0)
        {
            return text;
        }

        var pictures = text.Pictures.OrderBy(picture => picture.Position).ToList();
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

    private static TextParagraph Picture(BookPicture picture)
    {
        return new TextParagraph(picture.PageId, string.Empty, TextParagraphKind.Illustration, PictureId: picture.PictureId);
    }
}
