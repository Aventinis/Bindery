using Bindery.Core.Export;
using Bindery.Epub.Writing;

namespace Bindery.Epub.Tests.Writing;

/// <summary>
/// Writes the sample books to the folder named by <c>BINDERY_EPUB_SAMPLES</c>, where CI checks them with epubcheck.
/// Without the variable they are written to a temporary folder and only read back.
/// </summary>
public sealed class EpubSampleTests : IDisposable
{
    private const string SamplesVariable = "BINDERY_EPUB_SAMPLES";

    private readonly string _directory = Directory.CreateTempSubdirectory("bindery-epub-samples-").FullName;

    public void Dispose()
    {
        Directory.Delete(_directory, recursive: true);
    }

    [Fact]
    public async Task WriteSamples_WritesReadableEbooks()
    {
        var target = Environment.GetEnvironmentVariable(SamplesVariable) is { Length: > 0 } folder ? folder : _directory;
        Directory.CreateDirectory(target);
        var cover = SampleBooks.WriteCover(_directory);
        var samples = new Dictionary<string, EpubDocument>
        {
            ["chapters-with-cover.epub"] = SampleBooks.WithChapters(cover),
            ["chapters-without-cover.epub"] = SampleBooks.WithChapters(null),
            ["parts.epub"] = SampleBooks.WithParts(),
            ["illustrations.epub"] = SampleBooks.WithIllustrations(cover),
            ["plain.epub"] = SampleBooks.Plain(),
            ["empty.epub"] = SampleBooks.Empty(),
            ["long.epub"] = LongSampleBook.Create(cover),
        };

        foreach (var (name, document) in samples)
        {
            var path = Path.Combine(target, name);

            await using (var file = File.Create(path))
            {
                await new EpubWriter().WriteAsync(document, file, TestContext.Current.CancellationToken);
            }

            using var epub = new EpubArchive(await File.ReadAllBytesAsync(path, TestContext.Current.CancellationToken));
            Assert.Equal("application/epub+zip", epub.Text("mimetype"));
        }
    }
}
