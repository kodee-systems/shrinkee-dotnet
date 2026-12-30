using System.Net.Http.Headers;

namespace Shrinkee;

/// <summary>Which failures are worth another attempt, and after how long.</summary>
internal static class RetryPolicy
{
    public static bool IsTransient(ShrinkeeException error) => error.Code switch
    {
        "NETWORK_ERROR" => true,
        // The daily cap lifts at the next UTC day: waiting for it inside a call is pointless.
        "DAILY_CAP_REACHED" => false,
        _ => error.Status is 429 or 503,
    };

    public static TimeSpan Delay(ShrinkeeException error, int attempt) => error.RetryAfter is double seconds
        ? TimeSpan.FromSeconds(seconds)
        : TimeSpan.FromMilliseconds(200 * (1 << attempt));

    /// <summary>The header as seconds from now, whether it holds a number of seconds or a date.</summary>
    public static double? Seconds(RetryConditionHeaderValue? retryAfter)
    {
        var wait = retryAfter?.Delta ?? retryAfter?.Date - DateTimeOffset.UtcNow;
        return wait is TimeSpan time ? Math.Max(0, time.TotalSeconds) : null;
    }
}
