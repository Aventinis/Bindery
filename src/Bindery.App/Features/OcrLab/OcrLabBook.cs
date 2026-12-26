using Bindery.Core.Ocr;
using Bindery.Core.Text;

namespace Bindery.App.Features.OcrLab;

/// <summary>
/// The text pages of one lab variant in file order, kept only as the compact lines the post-processing needs.
/// </summary>
internal sealed class OcrLabBook(IPageLineExtractor lineExtractor)
{
    private readonly List<PageLines> _pages = [];
    private readonly Dictionary<Guid, string> _names = [];

    public int Count => _pages.Count;

    public IReadOnlyList<PageLines> Pages => _pages;

    public void Add(string name, OcrResult recognition)
    {
        var pageId = Guid.CreateVersion7();
        _names[pageId] = name;
        _pages.Add(lineExtractor.FromLayout(pageId, recognition));
    }

    /// <summary>The sample name of a page, e.g. <c>IMG_0001-left</c>.</summary>
    public string NameOf(Guid pageId)
    {
        return _names[pageId];
    }
}
