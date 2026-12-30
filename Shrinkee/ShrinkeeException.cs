namespace Shrinkee;

/// <summary>A call that failed, or one failed file of <see cref="ShrinkeeClient.ProcessManyAsync"/>.</summary>
public sealed class ShrinkeeException : Exception
{
    /// <summary>Creates an error, for example to imitate the API in a test.</summary>
    /// <param name="message">What went wrong.</param>
    /// <param name="code">The error code, for example <c>HTTP_INVALID_IMAGE</c>.</param>
    /// <param name="status">The HTTP status, or 0 when no response arrived.</param>
    /// <param name="details">The details of the error.</param>
    /// <param name="retryAfter">The seconds the API asked to wait.</param>
    /// <param name="requestId">The ID of the request.</param>
    public ShrinkeeException(
        string message,
        string code,
        int status,
        IReadOnlyDictionary<string, object?>? details = null,
        double? retryAfter = null,
        string? requestId = null)
        : base(message)
    {
        Code = code;
        Status = status;
        Details = details ?? new Dictionary<string, object?>();
        RetryAfter = retryAfter;
        RequestId = requestId;
    }

    /// <summary>The error code, for example <c>HTTP_INVALID_IMAGE</c>.</summary>
    public string Code { get; }

    /// <summary>The HTTP status, or 0 when no response arrived.</summary>
    public int Status { get; }

    /// <summary>The details of the error. Empty when there are none.</summary>
    public IReadOnlyDictionary<string, object?> Details { get; }

    /// <summary>The seconds the API asked to wait, when it did.</summary>
    public double? RetryAfter { get; }

    /// <summary>The ID of the request. Include it when you contact support.</summary>
    public string? RequestId { get; }
}
