namespace Shrinkee;

/// <summary>What <see cref="ShrinkeeClient.OptimizeAsync"/> and <see cref="ShrinkeeClient.ProcessAsync"/> do.</summary>
public sealed class ProcessOptions
{
    /// <summary><c>webp</c>, <c>avif</c>, <c>jpeg</c>, <c>png</c> or <c>jxl</c>. Default: the input format.</summary>
    public string? Format { get; init; }

    /// <summary>1 to 100. Default 75.</summary>
    public int? Quality { get; init; }

    /// <summary>The largest width in pixels.</summary>
    public int? MaxWidth { get; init; }

    /// <summary>The largest height in pixels.</summary>
    public int? MaxHeight { get; init; }

    /// <summary>Your own key for this job, 8 to 128 characters. Default: a new key for each call.</summary>
    public string? IdempotencyKey { get; init; }
}
