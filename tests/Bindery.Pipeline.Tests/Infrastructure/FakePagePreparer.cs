using Bindery.Core.Imaging;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>
/// Records the requests it is given and writes a few bytes instead of an image.
/// </summary>
internal sealed class FakePagePreparer : IPagePreparer
{
    public List<PagePreparationRequest> Requests { get; } = [];

    public async Task<PreparedPage> PrepareAsync(
        PagePreparationRequest request,
        Stream destination,
        CancellationToken cancellationToken = default)
    {
        Requests.Add(request);
        await destination.WriteAsync(new byte[] { 0xFF, 0xD8, 0xFF }, cancellationToken);

        return new PreparedPage(new PixelSize(3, 4), 1.5, true, 7);
    }
}
