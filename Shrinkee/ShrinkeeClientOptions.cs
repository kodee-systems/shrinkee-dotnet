namespace Shrinkee;

/// <summary>The settings of a <see cref="ShrinkeeClient"/>.</summary>
public sealed class ShrinkeeClientOptions
{
    /// <summary>The address of the API.</summary>
    public string BaseUrl { get; init; } = "https://api.shrinkee.com";

    /// <summary>Extra attempts after the first. Default: 2 for one image, 5 for each file of many.</summary>
    public int? MaxRetries { get; init; }

    /// <summary>The time limit of one attempt. Not used with your own <see cref="HttpClient"/>.</summary>
    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(60);

    /// <summary>Your own HTTP client. The SDK does not dispose it.</summary>
    public HttpClient? HttpClient { get; init; }
}
