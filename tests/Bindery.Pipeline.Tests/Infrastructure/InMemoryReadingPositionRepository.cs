using Bindery.Core.Reading;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>Keeps reading positions in a dictionary; does not check that the book exists.</summary>
internal sealed class InMemoryReadingPositionRepository : IReadingPositionRepository
{
    private readonly Dictionary<Guid, ReadingPosition> _positions = [];

    public Task<ReadingPosition?> GetAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_positions.GetValueOrDefault(bookId));
    }

    public Task SetAsync(ReadingPosition position, CancellationToken cancellationToken = default)
    {
        _positions[position.BookId] = position;

        return Task.CompletedTask;
    }
}
