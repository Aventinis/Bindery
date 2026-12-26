using Bindery.Core.Models;
using Bindery.Core.Ocr;
using Bindery.Core.Text;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>Suggests <see cref="Role"/> for every page and records the layouts it was given.</summary>
internal sealed class FakePageRoleClassifier : IPageRoleClassifier
{
    public PageRole Role { get; set; } = PageRole.Text;

    public List<OcrResult> Calls { get; } = [];

    public PageRole Suggest(OcrResult recognition)
    {
        Calls.Add(recognition);

        return Role;
    }
}
