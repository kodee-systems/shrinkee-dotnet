using Xunit;

namespace Shrinkee.Tests;

public sealed class RetryTests : StubTest
{
    [Fact]
    public async Task Idempotency_key_is_generated_and_reused()
    {
        Stub.Fn = n => n == 1
            ? new StubReply(429, Stub.Error("SERVER_BUSY", "busy"), "1")
            : null;
        using var client = Client();
        var result = await client.OptimizeAsync(Image());
        Assert.Equal("ok-image"u8.ToArray(), result.Data);
        Assert.Equal(2, Stub.Calls.Count);
        Assert.Equal(Stub.Calls[0].IdempotencyKey, Stub.Calls[1].IdempotencyKey);
        var uuidVersion4 = "^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$";
        Assert.Matches(uuidVersion4, Stub.Calls[0].IdempotencyKey);
    }

    [Fact]
    public async Task Retry_429_then_200()
    {
        Stub.Fn = n => n == 1 ? new StubReply(429, Stub.Error("SERVER_BUSY", "busy"), "1") : null;
        using var client = Client();
        var started = DateTime.UtcNow;
        var result = await client.ProcessAsync(Image());
        Assert.True(DateTime.UtcNow - started >= TimeSpan.FromMilliseconds(900));
        Assert.Equal("ok-image"u8.ToArray(), result.Data);
        Assert.Equal(2, Stub.Calls.Count);
    }

    [Fact]
    public async Task Retry_503_time_limit_then_200()
    {
        Stub.Fn = n => n == 1 ? new StubReply(503, Stub.Error("TIME_LIMIT", "slow"), "0") : null;
        using var client = Client();
        await client.ResizeAsync(Image(), new ResizeOptions { Width = 10 });
        Assert.Equal(2, Stub.Calls.Count);
        Assert.Equal("/v1/resize", Stub.Calls[0].Path);
    }

    [Fact]
    public async Task Daily_cap_is_not_retried()
    {
        Stub.Fn = _ => new StubReply(429, Stub.Error("DAILY_CAP_REACHED", "cap"), "40000");
        using var client = Client();
        var started = DateTime.UtcNow;
        var error = await Assert.ThrowsAsync<ShrinkeeException>(() => client.ProcessAsync(Image()));
        Assert.Equal("DAILY_CAP_REACHED", error.Code);
        Assert.Single(Stub.Calls);
        Assert.True(DateTime.UtcNow - started < TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task Single_call_retries_twice()
    {
        Stub.Fn = _ => new StubReply(429, Stub.Error("SERVER_BUSY", "busy"), "0");
        using var client = Client();
        var error = await Assert.ThrowsAsync<ShrinkeeException>(() => client.ProcessAsync(Image()));
        Assert.Equal(3, Stub.Calls.Count);
        Assert.Equal("SERVER_BUSY", error.Code);
        Assert.Equal(0, error.RetryAfter);
    }

    [Fact]
    public async Task Many_files_retry_five_times()
    {
        Stub.Fn = _ => new StubReply(503, Stub.Error("TIME_LIMIT", "slow"), "0");
        using var client = Client();
        var results = new List<FileResult>();
        await foreach (var item in client.ProcessManyAsync(new[] { Image() }))
            results.Add(item);
        Assert.Equal(6, Stub.Calls.Count);
        Assert.Equal("TIME_LIMIT", results[0].Error!.Code);
    }
}
