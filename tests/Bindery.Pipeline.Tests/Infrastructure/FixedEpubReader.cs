using Bindery.Core.Reading;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>Returns the same outline for every file and records which files were read.</summary>
internal sealed class FixedEpubReader(EpubOutline outline) : IEpubReader
{
    public List<string> ReadFiles { get; } = [];

    public Task<EpubOutline> ReadOutlineAsync(string filePath, CancellationToken cancellationToken = default)
    {
        ReadFiles.Add(filePath);

        return Task.FromResult(outline);
    }

    public Task<byte[]?> ReadEntryAsync(string filePath, string entryName, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<byte[]?>(null);
    }
}
