using System.Globalization;
using Bindery.Core.Export;
using Bindery.Core.Text;

namespace Bindery.Epub.Writing;

/// <summary>The picture of an illustration page, or within a text page (#92), with its place in the e-book.</summary>
/// <param name="Key">The picture (<see cref="EpubIllustration.Key"/>): its id within a text page, else the page.</param>
/// <param name="Id">The manifest id, e.g. <c>illustration-001</c>.</param>
/// <param name="FileName">The file inside the content folder, e.g. <c>images/illustration-001.jpg</c>.</param>
/// <param name="SourcePath">The JPEG file it is copied from.</param>
internal sealed record EpubPicture(Guid Key, string Id, string FileName, string SourcePath)
{
    /// <summary>
    /// The pictures the sections show, by key (<see cref="KeyOf"/>): only illustrations that a section places and that
    /// have a file, in reading order.
    /// </summary>
    public static IReadOnlyDictionary<Guid, EpubPicture> From(EpubDocument document, IReadOnlyList<EpubSection> sections)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(sections);

        var files = new Dictionary<Guid, string>();

        foreach (var illustration in document.Illustrations)
        {
            files.TryAdd(illustration.Key, illustration.ImagePath);
        }

        var pictures = new Dictionary<Guid, EpubPicture>();
        var placed = sections
            .SelectMany(section => section.Text.Paragraphs)
            .Where(paragraph => paragraph.Kind == TextParagraphKind.Illustration)
            .Select(KeyOf);

        foreach (var key in placed)
        {
            if (!pictures.ContainsKey(key) && files.TryGetValue(key, out var path))
            {
                pictures.Add(key, Create(key, pictures.Count, path));
            }
        }

        return pictures;
    }

    /// <summary>The picture an illustration paragraph shows: the picture within a text page, else the page.</summary>
    public static Guid KeyOf(TextParagraph paragraph)
    {
        ArgumentNullException.ThrowIfNull(paragraph);

        return paragraph.PictureId ?? paragraph.PageId;
    }

    private static EpubPicture Create(Guid key, int index, string path)
    {
        var id = "illustration-" + (index + 1).ToString("D3", CultureInfo.InvariantCulture);

        return new EpubPicture(key, id, EpubPaths.ImageFolder + id + ".jpg", path);
    }
}
