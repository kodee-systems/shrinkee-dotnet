using Xunit;

namespace Shrinkee.Tests;

public sealed class ProcessManyTests : StubTest
{
    [Fact]
    public async Task ProcessMany_401_is_fatal()
    {
        Stub.Fn = _ => new StubReply(401, Stub.Error("E_AUTH_INVALID_API_KEY", "rejected"));
        using var client = Client();
        var results = new List<FileResult>();
        await foreach (var item in client.ProcessManyAsync(new[]
        {
            new FileInput { Bytes = "one"u8.ToArray() },
            new FileInput { Bytes = "two"u8.ToArray() },
            new FileInput { Bytes = "three"u8.ToArray() },
        }, new ManyOptions { Operation = "optimize", Concurrency = 1 }))
            results.Add(item);
        Assert.Single(Stub.Calls);
        Assert.Equal(new[] { "0", "1", "2" }, results.Select(item => item.Id));
        Assert.Equal(401, results[0].Error!.Status);
        Assert.All(results.Skip(1), item => Assert.Equal("ABORTED_AFTER_FATAL", item.Error!.Code));
        Assert.Equal("E_AUTH_INVALID_API_KEY", results[1].Error!.Details["code"]);
    }

    [Fact]
    public async Task ProcessMany_respects_concurrency()
    {
        Stub.DelayMs = 300;
        using var client = Client();
        var files = Enumerable.Range(0, 8).Select(_ => new FileInput { Bytes = "x"u8.ToArray() });
        var count = 0;
        await foreach (var item in client.ProcessManyAsync(files, new ManyOptions { Concurrency = 2 }))
        {
            Assert.True(item.Ok);
            count++;
        }
        Assert.Equal(8, count);
        Assert.Equal(2, Stub.MaxInFlight);
        Assert.Equal(8, Stub.Calls.Count);
    }

    [Fact]
    public async Task ProcessMany_is_lazy()
    {
        Stub.DelayMs = 200;
        var pulls = 0;
        Stub.OnFirst = () => Stub.PullsAtFirst = pulls;
        IEnumerable<FileInput> Files()
        {
            for (var i = 0; i < 4; i++)
            {
                pulls++;
                yield return new FileInput { Bytes = new[] { (byte)i } };
            }
        }
        using var client = Client();
        var run = client.ProcessManyAsync(Files(), new ManyOptions { Concurrency = 1 });
        await using var enumerator = run.GetAsyncEnumerator();
        Assert.True(await enumerator.MoveNextAsync());
        Assert.True(enumerator.Current.Ok);
        Assert.InRange(Stub.PullsAtFirst, 1, 2);
    }

    [Fact]
    public async Task ProcessMany_rejects_a_file_over_50_mib()
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(dir.FullName, "huge.bin");
            await using (var handle = File.Create(path))
                handle.SetLength(Limits.MaxFileBytes + 1);
            using var client = Client();
            var results = new List<FileResult>();
            var files = new FileInput[] { new() { Path = path }, new() { Stream = new HugeStream() } };
            await foreach (var item in client.ProcessManyAsync(files, new ManyOptions { Concurrency = 2 }))
                results.Add(item);
            Assert.Empty(Stub.Calls);
            Assert.Equal(2, results.Count);
            Assert.All(results, item =>
            {
                Assert.Equal("HTTP_LIMIT_EXCEEDED", item.Error!.Code);
                Assert.Equal(413, item.Error.Status);
                Assert.Equal(true, item.Error.Details["local"]);
            });
        }
        finally { dir.Delete(true); }
    }

    [Fact]
    public async Task ProcessMany_refuses_concurrency_zero()
    {
        using var client = Client();
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(async () =>
        {
            await client.ProcessManyAsync([Image()], new ManyOptions { Concurrency = 0 }).ToListAsync();
        });
        Assert.Empty(Stub.Calls);
    }

    [Fact]
    public async Task Leaving_the_loop_cancels_the_running_requests()
    {
        Stub.Fn = call =>
        {
            if (call > 1) Thread.Sleep(5000);
            return null;
        };
        using var client = Client();
        var files = Enumerable.Range(0, 3).Select(_ => new FileInput { Bytes = new byte[] { 1 } });
        var watch = System.Diagnostics.Stopwatch.StartNew();
        await foreach (var _ in client.ProcessManyAsync(files, new ManyOptions { Concurrency = 3 }))
            break;
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(3), $"waited {watch.Elapsed}");
    }

    [Fact]
    public async Task A_wrong_value_is_refused_before_the_input_is_read()
    {
        IEnumerable<FileInput> Files()
        {
            Assert.Fail("the input was read");
            yield break;
        }
        using var client = Client();
        var run = client.ProcessManyAsync(Files(), new ManyOptions { Quality = 500 });
        await Assert.ThrowsAsync<ShrinkeeException>(async () => await run.ToListAsync());
        Assert.Empty(Stub.Calls);
    }

    [Fact]
    public async Task ProcessMany_stops_reading_when_the_caller_stops()
    {
        var pulls = 0;
        IEnumerable<FileInput> Files()
        {
            for (var i = 0; i < 100_000; i++)
            {
                Interlocked.Increment(ref pulls);
                yield return new FileInput { Bytes = new byte[] { 1 } };
            }
        }
        using var client = Client();
        var seen = 0;
        await foreach (var _ in client.ProcessManyAsync(Files(), new ManyOptions { Concurrency = 2 }))
        {
            if (++seen >= 5) break;
        }
        await Task.Delay(800);
        Assert.InRange(pulls, 1, 200);
        Assert.InRange(Stub.Calls.Count, 1, 200);
    }
}
