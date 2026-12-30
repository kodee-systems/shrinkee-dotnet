using System.Reflection;
using System.Text;
using Xunit;

namespace Shrinkee.Tests;

public sealed class FailureTests : StubTest
{
    [Fact]
    public void The_own_http_client_renews_its_connections()
    {
        using var client = Client();
        var handler = Assert.IsType<SocketsHttpHandler>(Field(Field(Field(client, "_api"), "_http"), "_handler"));
        Assert.InRange(handler.PooledConnectionLifetime, TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(15));
    }

    private static object Field(object owner, string name)
    {
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        for (var type = owner.GetType(); type is not null; type = type.BaseType)
        {
            if (type.GetField(name, Hidden) is { } field) return field.GetValue(owner)!;
        }
        throw new MissingFieldException(owner.GetType().Name, name);
    }

    [Fact]
    public async Task Array_details_are_kept()
    {
        var body = """{"error":{"code":"HTTP_INVALID_IMAGE","message":"no","details":{"sides":[1,"two"]}}}""";
        Stub.Fn = _ => new StubReply(422, Encoding.UTF8.GetBytes(body));
        using var client = Client();
        var error = await Assert.ThrowsAsync<ShrinkeeException>(() => client.OptimizeAsync(Image()));
        Assert.Equal(new List<object?> { 1L, "two" }, error.Details["sides"]);
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("\"blocked\"")]
    public async Task A_foreign_json_answer_is_still_an_api_error(string body)
    {
        Stub.Fn = _ => new StubReply(403, Encoding.UTF8.GetBytes(body));
        using var client = Client();
        var error = await Assert.ThrowsAsync<ShrinkeeException>(() => client.OptimizeAsync(Image()));
        Assert.Equal("HTTP_ERROR", error.Code);
        Assert.Equal(403, error.Status);
    }

    [Fact]
    public async Task Whoami_refuses_an_answer_that_is_not_an_object()
    {
        Stub.Fn = _ => new StubReply(200, "[]"u8.ToArray());
        using var client = Client();
        var error = await Assert.ThrowsAsync<ShrinkeeException>(() => client.WhoamiAsync());
        Assert.Equal("INVALID_RESPONSE", error.Code);
    }

    [Fact]
    public async Task A_retry_after_date_is_read()
    {
        var date = DateTimeOffset.UtcNow.AddHours(1).ToString("R");
        Stub.Fn = _ => new StubReply(429, Stub.Error("DAILY_CAP_REACHED", "cap"), date);
        using var client = Client();
        var error = await Assert.ThrowsAsync<ShrinkeeException>(() => client.OptimizeAsync(Image()));
        Assert.InRange(error.RetryAfter!.Value, 3500, 3600);
    }

    [Fact]
    public async Task A_canceled_whoami_is_canceled()
    {
        Stub.DelayMs = 2000;
        using var client = Client();
        using var cancel = new CancellationTokenSource(200);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.WhoamiAsync(cancel.Token));
    }

    [Fact]
    public async Task A_canceled_run_is_canceled()
    {
        Stub.DelayMs = 2000;
        using var client = Client();
        using var cancel = new CancellationTokenSource(200);
        var reported = new List<FileResult>();
        var options = new ManyOptions { OnResult = reported.Add };
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            async () => await client.ProcessManyAsync([Image()], options, cancel.Token).ToListAsync());
        Assert.Empty(reported);
    }

    [Fact]
    public async Task A_failing_input_ends_the_run()
    {
        static IEnumerable<FileInput> Files()
        {
            yield return Image();
            throw new InvalidOperationException("the folder is gone");
        }
        using var client = Client();
        var run = client.ProcessManyAsync(Files()).ToListAsync().AsTask();
        await Assert.ThrowsAsync<InvalidOperationException>(() => run.WaitAsync(TimeSpan.FromSeconds(10)));
    }

    [Fact]
    public async Task A_failing_callback_ends_the_run()
    {
        using var client = Client();
        var options = new ManyOptions { OnResult = _ => throw new InvalidOperationException("no") };
        var run = client.ProcessManyAsync([Image()], options).ToListAsync().AsTask();
        await Assert.ThrowsAsync<InvalidOperationException>(() => run.WaitAsync(TimeSpan.FromSeconds(10)));
    }
}
