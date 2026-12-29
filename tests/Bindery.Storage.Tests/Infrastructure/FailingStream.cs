namespace Bindery.Storage.Tests.Infrastructure;

/// <summary>
/// A readable stream that delivers some bytes and then fails, like an interrupted camera write.
/// </summary>
internal sealed class FailingStream(int bytesBeforeFailure) : Stream
{
    private int _remaining = bytesBeforeFailure;

    public override bool CanRead => true;

    public override bool CanSeek => false;

    public override bool CanWrite => false;

    public override long Length => throw new NotSupportedException();

    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    public override int Read(byte[] buffer, int offset, int count)
    {
        if (_remaining <= 0)
        {
            throw new IOException("Simulated failure while reading the image.");
        }

        var length = Math.Min(count, _remaining);
        Array.Fill(buffer, (byte)0xAB, offset, length);
        _remaining -= length;

        return length;
    }

    public override void Flush()
    {
    }

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}
