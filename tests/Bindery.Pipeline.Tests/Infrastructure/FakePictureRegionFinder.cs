using Bindery.Core.Imaging;
using Bindery.Core.Ocr;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>Finds <see cref="Regions"/> on every page, or throws <see cref="Failure"/>, and records the images it got.</summary>
internal sealed class FakePictureRegionFinder : IPictureRegionFinder
{
    public int Version { get; set; } = 1;

    public IReadOnlyList<PictureRegion> Regions { get; set; } = [];

    public Exception? Failure { get; set; }

    public List<string> Images { get; } = [];

    public Task<IReadOnlyList<PictureRegion>> FindAsync(
        string imagePath,
        OcrResult layout,
        CancellationToken cancellationToken = default)
    {
        Images.Add(imagePath);

        if (Failure is not null)
        {
            throw Failure;
        }

        return Task.FromResult(Regions);
    }
}
