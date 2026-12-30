namespace Shrinkee;

/// <summary>What <see cref="ShrinkeeClient.ResizeAsync"/> does. Set a width, a height or both.</summary>
public sealed class ResizeOptions
{
    /// <summary>The target width in pixels.</summary>
    public int? Width { get; init; }

    /// <summary>The target height in pixels.</summary>
    public int? Height { get; init; }

    /// <summary><c>fit</c> (default), <c>cover</c>, <c>contain</c>, <c>inside</c> or <c>outside</c>.</summary>
    public string? ResizeMode { get; init; }

    /// <summary><c>webp</c>, <c>avif</c>, <c>jpeg</c>, <c>png</c> or <c>jxl</c>. Default: the input format.</summary>
    public string? Format { get; init; }

    /// <summary>1 to 100. Default 75.</summary>
    public int? Quality { get; init; }

    /// <summary>Your own key for this job, 8 to 128 characters. Default: a new key for each call.</summary>
    public string? IdempotencyKey { get; init; }
}
