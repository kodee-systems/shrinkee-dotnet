namespace Shrinkee;

/// <summary>The image from one successful call.</summary>
public sealed class ImageResult
{
    /// <summary>Creates a result, for example to imitate the API in a test.</summary>
    /// <param name="data">The image.</param>
    /// <param name="contentType">The media type of the image.</param>
    /// <param name="requestId">The ID of the request.</param>
    /// <param name="originalKept">Whether the original came back.</param>
    public ImageResult(byte[] data, string contentType, string? requestId, bool originalKept = false)
    {
        Data = data;
        ContentType = contentType;
        RequestId = requestId;
        OriginalKept = originalKept;
    }

    /// <summary>The image.</summary>
    public byte[] Data { get; }

    /// <summary>The media type of the image, for example <c>image/webp</c>.</summary>
    public string ContentType { get; }

    /// <summary>The ID of the request. Include it when you contact support.</summary>
    public string? RequestId { get; }

    /// <summary>True when the original came back and was not billed.</summary>
    public bool OriginalKept { get; }
}
