using Bindery.Core.Imaging;
using Bindery.Core.Models;
using Bindery.Core.Preparation;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>
/// Writes a few bytes as the "prepared" image and records which pages were prepared with which options; with
/// <see cref="Fails"/> – or for a page in <see cref="FailingPages"/> – it throws as if the photo were missing. Pictures
/// across a double page are recorded in <see cref="Spreads"/>; with <see cref="SpreadsFail"/> joining them throws.
/// </summary>
internal sealed class FakePageImageService : IPageImageService
{
    public static readonly byte[] Image = [0xFF, 0xD8, 0xFF, 0x01];

    public List<Guid> Pages { get; } = [];

    public List<PagePreparationOptions?> Options { get; } = [];

    public bool Fails { get; set; }

    public HashSet<Guid> FailingPages { get; } = [];

    public List<(PagePicture Left, PagePicture Right, PagePreparationOptions? Options)> Spreads { get; } = [];

    public bool SpreadsFail { get; set; }

    public async Task<PreparedPage> PrepareAsync(
        Guid pageId,
        Stream destination,
        PagePreparationOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        Pages.Add(pageId);
        Options.Add(options);

        if (Fails || FailingPages.Contains(pageId))
        {
            throw new FileNotFoundException("The photo is missing.");
        }

        await destination.WriteAsync(Image, cancellationToken);

        return new PreparedPage(new PixelSize(2, 2), 0, false, 1);
    }

    public async Task<PixelSize> PrepareSpreadAsync(
        PagePicture left,
        PagePicture right,
        Stream destination,
        PagePreparationOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        Spreads.Add((left, right, options));

        if (SpreadsFail)
        {
            throw new InvalidDataException("The halves do not meet at the fold.");
        }

        await destination.WriteAsync(Image, cancellationToken);

        return new PixelSize(4, 2);
    }
}
