using Bindery.Core.Models;
using Bindery.Pipeline.Capturing;
using Bindery.Pipeline.Tests.Infrastructure;

namespace Bindery.Pipeline.Tests.Capturing;

public sealed class ScanSessionRecoveryTests : IDisposable
{
    private static readonly DateTimeOffset _scannedAt = new(2027, 1, 2, 20, 0, 0, TimeSpan.Zero);

    private readonly Guid _bookId = Guid.CreateVersion7();
    private readonly InMemoryScanSessionStore _store = new();
    private readonly InMemoryBookRepository _books = new();
    private readonly DirectoryBookFileStore _files = new();
    private readonly InMemoryCaptureRepository _captures;

    public ScanSessionRecoveryTests()
    {
        _captures = new InMemoryCaptureRepository(_files);
        _books.Add(_bookId, "Scanned book");
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        _files.Dispose();
    }

    [Fact]
    public async Task TakeInterruptedAsync_ReturnsTheSessionOfTheLastRunWithItsTitle()
    {
        CreateRecovery(_scannedAt).Remember(_bookId, insertPosition: null);

        var session = await CreateRecovery(_scannedAt.AddMinutes(5)).TakeInterruptedAsync(Token);

        Assert.Equal(new(_bookId, "Scanned book", null), session);
    }

    [Fact]
    public async Task TakeInterruptedAsync_OffersTheSessionOnlyOnce()
    {
        CreateRecovery(_scannedAt).Remember(_bookId, insertPosition: null);
        var recovery = CreateRecovery(_scannedAt.AddMinutes(5));

        var first = await recovery.TakeInterruptedAsync(Token);
        var second = await recovery.TakeInterruptedAsync(Token);

        Assert.NotNull(first);
        Assert.Null(second);
        Assert.Null(_store.Session);
    }

    [Fact]
    public async Task TakeInterruptedAsync_ReturnsNothingOnceTheScreenWasLeft()
    {
        var recovery = CreateRecovery(_scannedAt);
        recovery.Remember(_bookId, insertPosition: null);
        recovery.Forget();

        var session = await CreateRecovery(_scannedAt.AddMinutes(5)).TakeInterruptedAsync(Token);

        Assert.Null(session);
    }

    [Fact]
    public async Task TakeInterruptedAsync_WithoutSessionReturnsNothing()
    {
        var session = await CreateRecovery(_scannedAt).TakeInterruptedAsync(Token);

        Assert.Null(session);
    }

    [Fact]
    public async Task TakeInterruptedAsync_ForgetsTheSessionOfADeletedBook()
    {
        var deletedBook = Guid.CreateVersion7();
        CreateRecovery(_scannedAt).Remember(deletedBook, insertPosition: null);

        var session = await CreateRecovery(_scannedAt.AddMinutes(5)).TakeInterruptedAsync(Token);

        Assert.Null(session);
        Assert.Null(_store.Session);
    }

    [Theory]
    [InlineData(23, true)]
    [InlineData(25, false)]
    public async Task TakeInterruptedAsync_OffersSessionsUpToADayOld(int hours, bool offered)
    {
        CreateRecovery(_scannedAt).Remember(_bookId, insertPosition: null);

        var session = await CreateRecovery(_scannedAt.AddHours(hours)).TakeInterruptedAsync(Token);

        Assert.Equal(offered, session is not null);
        Assert.Null(_store.Session);
    }

    [Fact]
    public async Task TakeInterruptedAsync_KeepsTheInsertPosition()
    {
        await AddCapturesAsync(5);
        CreateRecovery(_scannedAt).Remember(_bookId, insertPosition: 3);

        var session = await CreateRecovery(_scannedAt.AddMinutes(5)).TakeInterruptedAsync(Token);

        Assert.Equal(3, session?.InsertPosition);
    }

    [Fact]
    public async Task TakeInterruptedAsync_KeepsTheInsertPositionWithinTheCaptures()
    {
        await AddCapturesAsync(2);
        CreateRecovery(_scannedAt).Remember(_bookId, insertPosition: 4);

        var session = await CreateRecovery(_scannedAt.AddMinutes(5)).TakeInterruptedAsync(Token);

        Assert.Equal(2, session?.InsertPosition);
    }

    [Fact]
    public void Remember_RefusesANegativeInsertPosition()
    {
        var recovery = CreateRecovery(_scannedAt);

        Assert.Throws<ArgumentOutOfRangeException>(() => recovery.Remember(_bookId, insertPosition: -1));
    }

    [Fact]
    public void Remember_StoresTheTime()
    {
        CreateRecovery(_scannedAt).Remember(_bookId, insertPosition: 1);

        Assert.Equal(new(_bookId, 1, _scannedAt), _store.Session);
    }

    private ScanSessionRecovery CreateRecovery(DateTimeOffset now)
    {
        return new ScanSessionRecovery(_store, _books, _captures, new FixedTimeProvider(now));
    }

    private async Task AddCapturesAsync(int count)
    {
        for (var i = 0; i < count; i++)
        {
            using var image = new MemoryStream([0xFF, 0xD8, 0xFF]);
            await _captures.AppendAsync(_bookId, CaptureMode.DoublePage, image, Token);
        }
    }
}
