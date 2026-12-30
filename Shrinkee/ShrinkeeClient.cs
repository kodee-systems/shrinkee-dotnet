using System.Net;

namespace Shrinkee;

/// <summary>The client of the Shrinkee API. It sends one image per request and is safe to share.</summary>
public sealed partial class ShrinkeeClient : IDisposable
{
    private readonly ApiConnection _api;
    private readonly int _retries;
    private readonly int _retriesOfMany;

    /// <summary>Creates a client.</summary>
    /// <param name="apiKey">Your API key.</param>
    /// <param name="options">Settings other than the defaults.</param>
    public ShrinkeeClient(string apiKey, ShrinkeeClientOptions? options = null)
    {
        options ??= new ShrinkeeClientOptions();
        if (options.MaxRetries < 0)
            throw new ArgumentOutOfRangeException(nameof(options), "max retries must be an integer >= 0");
        _retries = options.MaxRetries ?? 2;
        _retriesOfMany = options.MaxRetries ?? 5;
        _api = new ApiConnection(apiKey, options);
    }

    /// <summary>Compresses an image or converts it (POST /v1/process).</summary>
    /// <param name="file">The image.</param>
    /// <param name="options">The format, quality and size limits.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The new image.</returns>
    /// <exception cref="ShrinkeeException">The call failed.</exception>
    public Task<ImageResult> ProcessAsync(
        FileInput file,
        ProcessOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SendProcessAsync("/v1/process", file, options ?? new ProcessOptions(), cancellationToken);

    /// <summary>The same as <see cref="ProcessAsync"/>, on POST /v1/optimize.</summary>
    /// <param name="file">The image.</param>
    /// <param name="options">The format, quality and size limits.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The new image.</returns>
    /// <exception cref="ShrinkeeException">The call failed.</exception>
    public Task<ImageResult> OptimizeAsync(
        FileInput file,
        ProcessOptions? options = null,
        CancellationToken cancellationToken = default) =>
        SendProcessAsync("/v1/optimize", file, options ?? new ProcessOptions(), cancellationToken);

    /// <summary>Resizes an image and never enlarges it (POST /v1/resize).</summary>
    /// <param name="file">The image.</param>
    /// <param name="options">The target size, format and quality.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The new image.</returns>
    /// <exception cref="ShrinkeeException">The call failed.</exception>
    public async Task<ImageResult> ResizeAsync(
        FileInput file,
        ResizeOptions options,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        var request = ImageRequest.Resize(options);
        return await SendAsync(request, file, options.IdempotencyKey, _retries, null, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>Tells who the API key belongs to (GET /v1/whoami). It is not retried.</summary>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The user, account and workspace of the key.</returns>
    /// <exception cref="ShrinkeeException">The call failed.</exception>
    public async Task<Whoami> WhoamiAsync(CancellationToken cancellationToken = default)
    {
        _api.RequireKey();
        using var request = _api.CreateRequest(HttpMethod.Get, "/v1/whoami");
        using var response = await _api.SendAsync(request, cancellationToken).ConfigureAwait(false);
        var body = await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
        if (response.StatusCode != HttpStatusCode.OK) throw ApiErrors.FromResponse(response, body);
        return Whoami.Parse(body) ?? throw new ShrinkeeException(
            "whoami response was not JSON",
            "INVALID_RESPONSE",
            (int)response.StatusCode,
            requestId: response.Header("X-Request-Id"));
    }

    /// <summary>Releases the HTTP client, unless it is your own.</summary>
    public void Dispose() => _api.Dispose();

    private async Task<ImageResult> SendProcessAsync(
        string path,
        FileInput file,
        ProcessOptions options,
        CancellationToken cancellationToken)
    {
        var request = ImageRequest.Process(path, options);
        return await SendAsync(request, file, options.IdempotencyKey, _retries, null, cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task<ImageResult> SendAsync(
        ImageRequest request,
        FileInput file,
        string? idempotencyKey,
        int maxRetries,
        long? maxBytes,
        CancellationToken cancellationToken)
    {
        _api.RequireKey();
        var key = IdempotencyKey.Resolve(idempotencyKey);
        var image = await ImageFile.ReadAsync(file, maxBytes, cancellationToken).ConfigureAwait(false);
        return await _api.PostImageAsync(request, image, key, maxRetries, cancellationToken).ConfigureAwait(false);
    }
}
