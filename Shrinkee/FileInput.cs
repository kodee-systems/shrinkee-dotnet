namespace Shrinkee;

/// <summary>
/// One image to send. Set exactly one of <see cref="Path"/>, <see cref="Bytes"/> and <see cref="Stream"/>.
/// </summary>
public sealed class FileInput
{
    /// <summary>Your own ID for this file, repeated in <see cref="FileResult.Id"/>.</summary>
    public string? Id { get; init; }

    /// <summary>The file name to send. Default: the name in <see cref="Path"/>.</summary>
    public string? Name { get; init; }

    /// <summary>A file on disk.</summary>
    public string? Path { get; init; }

    /// <summary>An image in memory.</summary>
    public byte[]? Bytes { get; init; }

    /// <summary>A stream, read from its current position. The SDK does not close it.</summary>
    public Stream? Stream { get; init; }
}
