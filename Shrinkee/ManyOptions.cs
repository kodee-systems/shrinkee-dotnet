namespace Shrinkee;

/// <summary>What <see cref="ShrinkeeClient.ProcessManyAsync"/> does with each file.</summary>
public sealed class ManyOptions
{
    /// <summary><c>optimize</c> (default) or <c>resize</c>.</summary>
    public string Operation { get; init; } = "optimize";

    /// <summary>Images sent at the same time, 1 to 16. Default 4.</summary>
    public int Concurrency { get; init; } = 4;

    /// <summary><c>webp</c>, <c>avif</c>, <c>jpeg</c>, <c>png</c> or <c>jxl</c>. Default: the input format.</summary>
    public string? Format { get; init; }

    /// <summary>1 to 100. Default 75.</summary>
    public int? Quality { get; init; }

    /// <summary>The largest width in pixels, for <c>optimize</c>.</summary>
    public int? MaxWidth { get; init; }

    /// <summary>The largest height in pixels, for <c>optimize</c>.</summary>
    public int? MaxHeight { get; init; }

    /// <summary>The target width in pixels, for <c>resize</c>.</summary>
    public int? Width { get; init; }

    /// <summary>The target height in pixels, for <c>resize</c>.</summary>
    public int? Height { get; init; }

    /// <summary><c>fit</c>, <c>cover</c>, <c>contain</c>, <c>inside</c> or <c>outside</c>, for <c>resize</c>.</summary>
    public string? ResizeMode { get; init; }

    /// <summary>Called with each result before it is returned, for example to show progress.</summary>
    public Action<FileResult>? OnResult { get; init; }
}
