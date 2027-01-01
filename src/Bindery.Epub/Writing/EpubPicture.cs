using System.Globalization;
using Bindery.Core.Export;
using Bindery.Core.Text;

namespace Bindery.Epub.Writing;

/// <summary>The picture of an illustration page with its place in the e-book.</summary>
/// <param name="PageId">The illustration page.</param>
/// <param name="Id">The manifest id, e.g. <c>illustration-001</c>.</param>
/// <param name="FileName">The file inside the content folder, e.g. <c>images/illustration-001.jpg</c>.</param>
/// <param name="SourcePath">The JPEG file it is copied from.</param>
internal sealed record EpubPicture(Guid PageId, string Id, string FileName, string SourcePath)
{
    /// <summary>
    /// The pictures the sections show, by page: only illustrations that a section places and that have a file, in
    /// reading order.
    /// </summary>
    public static IReadOnlyDictionary<Guid, EpubPicture> From(EpubDocument document, IReadOnlyList<EpubSection> sections)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(sections);

        var files = new Dictionary<Guid, string>();

        foreach (var illustration in document.Illustrations)
        {
            files.TryAdd(illustration.PageId, illustration.ImagePath);
        }

        var pictures = new Dictionary<Guid, EpubPicture>();
        var placed = sections
            .SelectMany(section => section.Text.Paragraphs)
            .Where(paragraph => paragraph.Kind == TextParagraphKind.Illustration)
            .Select(paragraph => paragraph.PageId);

        foreach (var pageId in placed)
        {
            if (!pictures.ContainsKey(pageId) && files.TryGetValue(pageId, out var path))
            {
                pictures.Add(pageId, Create(pageId, pictures.Count, path));
            }
        }

        return pictures;
    }

    private static EpubPicture Create(Guid pageId, int index, string path)
    {
        var id = "illustration-" + (index + 1).ToString("D3", CultureInfo.InvariantCulture);

        return new EpubPicture(pageId, id, EpubPaths.ImageFolder + id + ".jpg", path);
    }
}
