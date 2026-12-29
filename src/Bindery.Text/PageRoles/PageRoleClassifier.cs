using Bindery.Core.Models;
using Bindery.Core.Ocr;
using Bindery.Core.Text;
using Bindery.Text.ReadingOrder;

namespace Bindery.Text.PageRoles;

/// <inheritdoc cref="IPageRoleClassifier"/>
/// <remarks>
/// Uses only the recognized layout. A page is the printed contents if many lines end in a page number set
/// apart from its title (<see cref="ContentsCue"/>), and an illustration if it holds many short labels
/// scattered over the area and no running text (<see cref="IllustrationCue"/>). Everything else – also a
/// title page, a dedication, the end of a chapter or a blank page – stays text.
/// </remarks>
internal sealed class PageRoleClassifier : IPageRoleClassifier
{
    public PageRole Suggest(OcrResult recognition)
    {
        ArgumentNullException.ThrowIfNull(recognition);

        var lines = recognition.Blocks
            .SelectMany(block => block.Lines)
            .Where(line => line.Text.Trim().Length > 0 && line.Bounds.Height > 0)
            .ToList();

        if (lines.Count == 0)
        {
            return PageRole.Text;
        }

        var lineHeight = LineHeight.Typical(lines.Select(TextPiece.From).ToList());

        if (ContentsCue.IsContents(lines, lineHeight))
        {
            return PageRole.Contents;
        }

        return IllustrationCue.IsIllustration(lines, lineHeight) ? PageRole.Illustration : PageRole.Text;
    }
}
