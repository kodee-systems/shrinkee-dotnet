namespace Shrinkee.Tests;

/// <summary>A stream over 50 MiB that fails when it is read.</summary>
internal sealed class HugeStream : Stream
{
    public override bool CanRead => true;
    public override bool CanSeek => true;
    public override bool CanWrite => false;
    public override long Length => Limits.MaxFileBytes + 1;
    public override long Position { get; set; }
    public override void Flush() { }
    public override int Read(byte[] buffer, int offset, int count) =>
        throw new InvalidOperationException("the file was read");
    public override long Seek(long offset, SeekOrigin origin) => Length;
    public override void SetLength(long value) { }
    public override void Write(byte[] buffer, int offset, int count) { }
}
