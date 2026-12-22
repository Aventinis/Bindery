using Bindery.Core.Models;
using Bindery.Core.Storage;

namespace Bindery.Pipeline.Tests.Infrastructure;

/// <summary>
/// Keeps captures in a list and their images in a file store, like the SQLite repository does.
/// </summary>
internal sealed class InMemoryCaptureRepository(IBookFileStore files) : ICaptureRepository
{
    private readonly List<ScanCapture> _captures = [];

    public IReadOnlyList<ScanCapture> Captures => _captures;

    public async Task<ScanCapture> AppendAsync(Guid bookId, CaptureMode mode, Stream image, CancellationToken cancellationToken = default)
    {
        var position = _captures.Count(capture => capture.BookId == bookId);
        var capture = new ScanCapture(Guid.CreateVersion7(), bookId, position, mode, DateTimeOffset.UnixEpoch);
        await files.WriteFileAsync(bookId, BookFileKind.Capture, capture.Id, ".jpg", image, cancellationToken);
        _captures.Add(capture);

        return capture;
    }

    public Task<ScanCapture> InsertAsync(Guid bookId, int position, CaptureMode mode, Stream image, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }

    public Task<ScanCapture?> GetAsync(Guid captureId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_captures.SingleOrDefault(capture => capture.Id == captureId));
    }

    public Task<IReadOnlyList<ScanCapture>> GetByBookAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<ScanCapture> result = [.. _captures.Where(capture => capture.BookId == bookId).OrderBy(capture => capture.Position)];

        return Task.FromResult(result);
    }

    public Task MoveAsync(Guid captureId, int newPosition, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }

    public Task SetModeAsync(Guid captureId, CaptureMode mode, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }

    public Task<bool> DeleteAsync(Guid captureId, CancellationToken cancellationToken = default)
    {
        var capture = _captures.SingleOrDefault(candidate => candidate.Id == captureId);

        if (capture is null)
        {
            return Task.FromResult(false);
        }

        _captures.Remove(capture);
        files.DeleteFiles(capture.BookId, BookFileKind.Capture, capture.Id);
        files.DeleteFiles(capture.BookId, BookFileKind.Thumbnail, capture.Id);

        return Task.FromResult(true);
    }
}
