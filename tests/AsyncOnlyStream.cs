namespace Shrinkee.Tests;

/// <summary>A stream that refuses blocking reads, like the request body in ASP.NET Core.</summary>
internal sealed class AsyncOnlyStream(byte[] data) : MemoryStream(data)
{
    public override int Read(byte[] buffer, int offset, int count) => throw new InvalidOperationException();

    public override void CopyTo(Stream destination, int bufferSize) => throw new InvalidOperationException();

    public override Task CopyToAsync(Stream destination, int bufferSize, CancellationToken cancellationToken) =>
        destination.WriteAsync(ToArray().AsMemory((int)Position), cancellationToken).AsTask();
}
