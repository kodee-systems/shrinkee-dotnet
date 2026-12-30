using System.Net;
using System.Text.Json;

namespace Shrinkee.Tests;

/// <summary>A local HTTP server that records each call and answers as the test says.</summary>
internal sealed record StubReply(
    int Status,
    byte[] Body,
    string? RetryAfter = null,
    string RequestId = "req_test",
    string? ShrinkeeResult = null);

internal sealed class Call
{
    public string Method { get; init; } = "";
    public string Path { get; init; } = "";
    public string Authorization { get; init; } = "";
    public string IdempotencyKey { get; init; } = "";
    public string ContentType { get; init; } = "";
    public byte[] Body { get; init; } = Array.Empty<byte>();
}

internal sealed class Stub : IDisposable
{
    public static byte[] Error(string code, string message) =>
        JsonSerializer.SerializeToUtf8Bytes(new { error = new { code, message, details = new { } } });

    private readonly HttpListener _listener = new();
    private readonly CancellationTokenSource _cancel = new();
    private readonly object _gate = new();
    private int _inflight;

    public Stub()
    {
        var port = FreePort();
        BaseUrl = $"http://127.0.0.1:{port}";
        _listener.Prefixes.Add(BaseUrl + "/");
        _listener.Start();
        _ = Loop();
    }

    public string BaseUrl { get; }
    public List<Call> Calls { get; } = new();
    public Func<int, StubReply?>? Fn { get; set; }
    public int DelayMs { get; set; }
    public int MaxInFlight { get; private set; }
    public int PullsAtFirst { get; set; }
    public Action? OnFirst { get; set; }

    public void Dispose()
    {
        _cancel.Cancel();
        _listener.Close();
    }

    private static int FreePort()
    {
        var tcp = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        tcp.Start();
        var port = ((IPEndPoint)tcp.LocalEndpoint).Port;
        tcp.Stop();
        return port;
    }

    private async Task Loop()
    {
        while (!_cancel.IsCancellationRequested)
        {
            HttpListenerContext context;
            try { context = await _listener.GetContextAsync(); }
            catch { break; }
            _ = Task.Run(() => Handle(context));
        }
    }

    private async Task Handle(HttpListenerContext context)
    {
        var request = context.Request;
        using var buffer = new MemoryStream();
        await request.InputStream.CopyToAsync(buffer);
        var body = buffer.ToArray();
        Call call;
        int n;
        lock (_gate)
        {
            _inflight++;
            if (_inflight > MaxInFlight) MaxInFlight = _inflight;
            call = new Call
            {
                Method = request.HttpMethod,
                Path = request.Url?.AbsolutePath ?? "",
                Authorization = request.Headers["Authorization"] ?? "",
                IdempotencyKey = request.Headers["Idempotency-Key"] ?? "",
                ContentType = request.ContentType ?? "",
                Body = body,
            };
            Calls.Add(call);
            n = Calls.Count;
            if (n == 1) OnFirst?.Invoke();
        }
        try
        {
            if (DelayMs > 0) await Task.Delay(DelayMs);
            var scripted = Fn?.Invoke(n);
            var status = scripted?.Status ?? 200;
            var payload = scripted?.Body ?? "ok-image"u8.ToArray();
            var response = context.Response;
            response.StatusCode = status;
            if (scripted?.RetryAfter is string retry) response.Headers["Retry-After"] = retry;
            response.Headers["X-Request-Id"] = scripted?.RequestId ?? "req_test";
            if (scripted?.ShrinkeeResult is string result) response.Headers["X-Shrinkee-Result"] = result;
            if (status == 200) response.ContentType = "image/webp";
            else response.ContentType = "application/json";
            response.ContentLength64 = payload.Length;
            await response.OutputStream.WriteAsync(payload);
            response.OutputStream.Close();
        }
        finally
        {
            lock (_gate) _inflight--;
        }
    }
}
