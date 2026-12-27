using Bindery.Core.Imaging;
using Bindery.Core.Preparation;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>
/// Writes a few bytes as the "prepared" image and records which pages were prepared with which options; with
/// <see cref="Fails"/> it throws as if the photo were missing.
/// </summary>
internal sealed class FakePageImageService : IPageImageService
{
    public static readonly byte[] Image = [0xFF, 0xD8, 0xFF, 0x01];

    public List<Guid> Pages { get; } = [];

    public List<PagePreparationOptions?> Options { get; } = [];

    public bool Fails { get; set; }

    public async Task<PreparedPage> PrepareAsync(
        Guid pageId,
        Stream destination,
        PagePreparationOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        Pages.Add(pageId);
        Options.Add(options);

        if (Fails)
        {
            throw new FileNotFoundException("The photo is missing.");
        }

        await destination.WriteAsync(Image, cancellationToken);

        return new PreparedPage(new PixelSize(2, 2), 0, false, 1);
    }
}
