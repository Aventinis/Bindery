using Bindery.Core.Models;
using Bindery.Core.Ocr;
using Bindery.Core.Text;

namespace Bindery.App.Features.OcrLab;

/// <summary>
/// The pages of one lab variant in file order: the text pages kept only as the compact lines the post-processing
/// needs, the entries of contents pages (#53) and the order of all pages.
/// </summary>
internal sealed class OcrLabBook(IPageLineExtractor lineExtractor, IContentsReader contentsReader)
{
    private readonly List<PageLines> _pages = [];
    private readonly List<Guid> _pageOrder = [];
    private readonly List<ContentsEntry> _contents = [];
    private readonly Dictionary<Guid, string> _names = [];

    public int Count => _pages.Count;

    /// <summary>The text pages.</summary>
    public IReadOnlyList<PageLines> Pages => _pages;

    /// <summary>Every page in file order, also those left out of the book text.</summary>
    public IReadOnlyList<Guid> PageOrder => _pageOrder;

    /// <summary>The entries of the contents pages in file order.</summary>
    public IReadOnlyList<ContentsEntry> Contents => _contents;

    public void Add(string name, OcrResult recognition, PageRole role)
    {
        var pageId = Guid.CreateVersion7();
        _names[pageId] = name;
        _pageOrder.Add(pageId);

        if (role.IsBookText())
        {
            _pages.Add(lineExtractor.FromLayout(pageId, recognition));
        }
        else if (role == PageRole.Contents)
        {
            _contents.AddRange(contentsReader.Read(recognition));
        }
    }

    /// <summary>The sample name of a page, e.g. <c>IMG_0001-left</c>.</summary>
    public string NameOf(Guid pageId)
    {
        return _names[pageId];
    }
}
