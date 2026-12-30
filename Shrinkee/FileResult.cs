using System.Diagnostics.CodeAnalysis;

namespace Shrinkee;

/// <summary>What happened to one file of <see cref="ShrinkeeClient.ProcessManyAsync"/>.</summary>
public sealed class FileResult
{
    /// <summary>Your <see cref="FileInput.Id"/>, else the path, else the position in the input.</summary>
    public required string Id { get; init; }

    /// <summary>True when there is a <see cref="Result"/>, false when there is an <see cref="Error"/>.</summary>
    [MemberNotNullWhen(true, nameof(Result))]
    [MemberNotNullWhen(false, nameof(Error))]
    public bool Ok => Result is not null;

    /// <summary>The new image.</summary>
    public ImageResult? Result { get; init; }

    /// <summary>Why there is no image.</summary>
    public ShrinkeeException? Error { get; init; }
}
