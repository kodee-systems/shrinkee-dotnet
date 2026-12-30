namespace Shrinkee;

/// <summary>The bytes and the name of one image, read before the first attempt.</summary>
internal sealed record ImageFile(byte[] Data, string Name)
{
    public static async Task<ImageFile> ReadAsync(FileInput file, long? maxBytes, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(file);
        var sources = new object?[] { file.Path, file.Bytes, file.Stream };
        if (sources.Count(source => source is not null) > 1)
            throw ApiErrors.InvalidRequest("set only one of Path, Bytes and Stream");

        // A size that is known up front is checked before the file is loaded into memory.
        CheckSize(KnownSize(file), maxBytes);
        var data = await ReadBytesAsync(file, cancellationToken).ConfigureAwait(false);
        CheckSize(data.LongLength, maxBytes);
        if (data.Length == 0) throw ApiErrors.InvalidRequest("the file is empty");

        var name = string.IsNullOrWhiteSpace(file.Name) ? System.IO.Path.GetFileName(file.Path) : file.Name;
        return new ImageFile(data, string.IsNullOrWhiteSpace(name) ? "image" : name);
    }

    private static long KnownSize(FileInput file)
    {
        if (!string.IsNullOrEmpty(file.Path)) return new FileInfo(file.Path).Length;
        if (file.Stream is { CanSeek: true } stream) return stream.Length - stream.Position;
        return file.Bytes?.LongLength ?? 0;
    }

    private static void CheckSize(long size, long? maxBytes)
    {
        if (size > maxBytes) throw ApiErrors.FileTooLarge(size);
    }

    private static async Task<byte[]> ReadBytesAsync(FileInput file, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(file.Path))
            return await File.ReadAllBytesAsync(file.Path, cancellationToken).ConfigureAwait(false);
        if (file.Stream is null) return file.Bytes ?? [];
        using var buffer = new MemoryStream();
        await file.Stream.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);
        return buffer.ToArray();
    }
}
