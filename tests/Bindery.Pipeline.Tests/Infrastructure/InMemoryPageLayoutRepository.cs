using Bindery.Core.Ocr;
using Bindery.Core.Storage;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>Keeps page layouts in a dictionary.</summary>
internal sealed class InMemoryPageLayoutRepository : IPageLayoutRepository
{
    public Dictionary<Guid, OcrResult> Layouts { get; } = [];

    public Task<OcrResult?> GetAsync(Guid pageId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Layouts.GetValueOrDefault(pageId));
    }
}
