namespace Shrinkee;

/// <summary>The limits of the API.</summary>
public static class Limits
{
    /// <summary>The largest file the API takes: 50 MiB.</summary>
    public const long MaxFileBytes = 50L * 1024 * 1024;

    /// <summary>The largest picture in pixels, width times height: 33,554,432.</summary>
    public const long MaxPixels = 2048L * 65536 / 4;

    /// <summary>The longest side in pixels.</summary>
    public const int MaxDimension = 16_384;

    /// <summary>The quality the API uses when none is given.</summary>
    public const int DefaultQuality = 75;
}
