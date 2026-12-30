using System.Net;
using System.Net.Http.Headers;

namespace Shrinkee;

/// <summary>Sends HTTP requests to the API with the key, and retries those that may succeed later.</summary>
internal sealed class ApiConnection : IDisposable
{
    private static readonly string UserAgent =
        "shrinkee-dotnet/" + typeof(ApiConnection).Assembly.GetName().Version!.ToString(3);

    private readonly string _apiKey;
    private readonly string _baseUrl;
    private readonly HttpClient _http;
    private readonly bool _ownsHttp;

    public ApiConnection(string apiKey, ShrinkeeClientOptions options)
    {
        _apiKey = (apiKey ?? "").Trim();
        var baseUrl = string.IsNullOrWhiteSpace(options.BaseUrl)
            ? new ShrinkeeClientOptions().BaseUrl
            : options.BaseUrl;
        _baseUrl = baseUrl.TrimEnd('/');
        _ownsHttp = options.HttpClient is null;
        _http = options.HttpClient ?? OwnClient(options.Timeout);
    }

    // A connection that lives as long as the client would never look the host name up again.
    private static HttpClient OwnClient(TimeSpan timeout) =>
        new(new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(5) }) { Timeout = timeout };

    public void RequireKey()
    {
        if (_apiKey.Length == 0) throw new ShrinkeeException("API key is required", "MISSING_API_KEY", 401);
    }

    public HttpRequestMessage CreateRequest(HttpMethod method, string path)
    {
        var request = new HttpRequestMessage(method, _baseUrl + path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
        request.Headers.TryAddWithoutValidation("User-Agent", UserAgent);
        return request;
    }

    /// <summary>One attempt. A request that got no response fails with NETWORK_ERROR.</summary>
    public async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        try
        {
            return await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception error) when (
            error is HttpRequestException or OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            throw new ShrinkeeException(error.Message, "NETWORK_ERROR", 0);
        }
    }

    public async Task<ImageResult> PostImageAsync(
        ImageRequest request,
        ImageFile image,
        string idempotencyKey,
        int maxRetries,
        CancellationToken cancellationToken)
    {
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                return await PostOnceAsync(request, image, idempotencyKey, cancellationToken).ConfigureAwait(false);
            }
            catch (ShrinkeeException error) when (attempt < maxRetries && RetryPolicy.IsTransient(error))
            {
                await Task.Delay(RetryPolicy.Delay(error, attempt), cancellationToken).ConfigureAwait(false);
            }
        }
    }

    public void Dispose()
    {
        if (_ownsHttp) _http.Dispose();
    }

    private async Task<ImageResult> PostOnceAsync(
        ImageRequest request,
        ImageFile image,
        string idempotencyKey,
        CancellationToken cancellationToken)
    {
        using var message = CreateRequest(HttpMethod.Post, request.Path);
        using var content = request.ToContent(image);
        message.Content = content;
        message.Headers.TryAddWithoutValidation("Idempotency-Key", idempotencyKey);
        using var response = await SendAsync(message, cancellationToken).ConfigureAwait(false);
        var body = await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
        if (response.StatusCode != HttpStatusCode.OK) throw ApiErrors.FromResponse(response, body);
        var originalKept = string.Equals(
            response.Header("X-Shrinkee-Result")?.Trim(), "original-kept", StringComparison.OrdinalIgnoreCase);
        return new ImageResult(
            body,
            response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream",
            response.Header("X-Request-Id"),
            originalKept);
    }
}
