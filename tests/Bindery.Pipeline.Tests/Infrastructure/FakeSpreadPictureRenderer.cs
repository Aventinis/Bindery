using Bindery.Core.Imaging;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>
/// Records the requests it is given and writes a few bytes instead of a picture. With a <see cref="Gate"/> it waits
/// for the gate before it finishes.
/// </summary>
internal sealed class FakeSpreadPictureRenderer : ISpreadPictureRenderer
{
    public List<SpreadPictureRequest> Requests { get; } = [];

    /// <summary>When set, every rendering waits until it completes.</summary>
    public TaskCompletionSource? Gate { get; set; }

    public async Task<PixelSize> RenderAsync(SpreadPictureRequest request, Stream destination, CancellationToken cancellationToken = default)
    {
        lock (Requests)
        {
            Requests.Add(request);
        }

        if (Gate is { } gate)
        {
            await gate.Task.WaitAsync(cancellationToken);
        }

        await destination.WriteAsync(new byte[] { 0xFF, 0xD8, 0xFF, 0x02 }, cancellationToken);

        return new PixelSize(8, 3);
    }
}
