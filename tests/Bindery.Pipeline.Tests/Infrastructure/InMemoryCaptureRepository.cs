using Bindery.Core.Models;
using Bindery.Core.Storage;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>
/// Keeps captures in a list and their images in a file store, like the SQLite repository does. Reading
/// <see cref="Captures"/> is safe while another thread changes the list.
/// </summary>
internal sealed class InMemoryCaptureRepository(IBookFileStore files) : ICaptureRepository
{
    private readonly List<ScanCapture> _captures = [];
    private readonly Lock _lock = new();

    /// <summary>All captures of all books, ordered by position.</summary>
    public IReadOnlyList<ScanCapture> Captures
    {
        get
        {
            lock (_lock)
            {
                return [.. _captures.OrderBy(capture => capture.Position)];
            }
        }
    }

    public Task<ScanCapture> AppendAsync(Guid bookId, CaptureMode mode, Stream image, CancellationToken cancellationToken = default)
    {
        var position = _captures.Count(capture => capture.BookId == bookId);

        return InsertAsync(bookId, position, mode, image, cancellationToken);
    }

    public async Task<ScanCapture> InsertAsync(Guid bookId, int position, CaptureMode mode, Stream image, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(position, _captures.Count(capture => capture.BookId == bookId));

        var capture = new ScanCapture(Guid.CreateVersion7(), bookId, position, mode, DateTimeOffset.UnixEpoch);
        await files.WriteFileAsync(bookId, BookFileKind.Capture, capture.Id, ".jpg", image, cancellationToken);
        lock (_lock)
        {
            Shift(bookId, fromPosition: position, by: 1);
            _captures.Add(capture);
        }

        return capture;
    }

    public Task<ScanCapture?> GetAsync(Guid captureId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Captures.SingleOrDefault(capture => capture.Id == captureId));
    }

    public Task<IReadOnlyList<ScanCapture>> GetByBookAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<ScanCapture> result = [.. Captures.Where(capture => capture.BookId == bookId)];

        return Task.FromResult(result);
    }

    public Task MoveAsync(Guid captureId, int newPosition, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }

    public Task ReorderAsync(Guid bookId, IReadOnlyList<Guid> captureIds, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }

    public Task SetModeAsync(Guid captureId, CaptureMode mode, CancellationToken cancellationToken = default)
    {
        var capture = _captures.SingleOrDefault(candidate => candidate.Id == captureId)
            ?? throw new EntityNotFoundException(nameof(ScanCapture), captureId);

        _captures[_captures.IndexOf(capture)] = capture with { Mode = mode };

        return Task.CompletedTask;
    }

    public Task<bool> DeleteAsync(Guid captureId, CancellationToken cancellationToken = default)
    {
        var capture = Captures.SingleOrDefault(candidate => candidate.Id == captureId);

        if (capture is null)
        {
            return Task.FromResult(false);
        }

        lock (_lock)
        {
            _captures.Remove(capture);
            Shift(capture.BookId, fromPosition: capture.Position + 1, by: -1);
        }

        files.DeleteFiles(capture.BookId, BookFileKind.Capture, capture.Id);
        files.DeleteFiles(capture.BookId, BookFileKind.Thumbnail, capture.Id);

        return Task.FromResult(true);
    }

    private void Shift(Guid bookId, int fromPosition, int by)
    {
        for (var index = 0; index < _captures.Count; index++)
        {
            var capture = _captures[index];

            if (capture.BookId == bookId && capture.Position >= fromPosition)
            {
                _captures[index] = capture with { Position = capture.Position + by };
            }
        }
    }
}
