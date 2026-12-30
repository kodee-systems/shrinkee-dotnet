using System.Text;
using Xunit;

namespace Shrinkee.Tests;

public sealed class InputTests : StubTest
{
    [Fact]
    public async Task An_empty_input_is_refused_before_a_request()
    {
        using var client = Client();
        var empty = new[]
        {
            new FileInput(),
            new FileInput { Bytes = [] },
            new FileInput { Stream = new MemoryStream() },
        };
        foreach (var file in empty)
        {
            var error = await Assert.ThrowsAsync<ShrinkeeException>(() => client.OptimizeAsync(file));
            Assert.Equal("INVALID_REQUEST", error.Code);
        }
        Assert.Empty(Stub.Calls);
    }

    [Fact]
    public async Task Two_sources_are_refused()
    {
        using var client = Client();
        var file = new FileInput { Path = "photo.jpg", Bytes = [1] };
        var error = await Assert.ThrowsAsync<ShrinkeeException>(() => client.OptimizeAsync(file));
        Assert.Equal("INVALID_REQUEST", error.Code);
        Assert.Empty(Stub.Calls);
    }

    [Fact]
    public async Task A_missing_file_keeps_its_own_exception()
    {
        using var client = Client();
        await Assert.ThrowsAsync<FileNotFoundException>(
            () => client.OptimizeAsync(new FileInput { Path = "no-such-file.png" }));
        Assert.Empty(Stub.Calls);
    }

    [Fact]
    public async Task A_missing_file_among_many_is_an_invalid_request()
    {
        using var client = Client();
        var files = new[] { new FileInput { Path = "no-such-file.png" }, Image() };
        var results = await client.ProcessManyAsync(files, new ManyOptions { Concurrency = 1 }).ToListAsync();
        Assert.Equal("INVALID_REQUEST", results[0].Error!.Code);
        Assert.True(results[1].Ok);
        Assert.Single(Stub.Calls);
    }

    [Fact]
    public async Task A_stream_is_read_without_blocking_from_its_position()
    {
        using var client = Client();
        var stream = new AsyncOnlyStream(Encoding.UTF8.GetBytes("skip-rest")) { Position = 5 };
        await client.OptimizeAsync(new FileInput { Stream = stream });
        Assert.Equal("rest", Encoding.UTF8.GetString(Form.Parse(Stub.Calls[0]).Files[0]));
    }

    [Fact]
    public async Task A_quote_or_line_break_in_a_name_is_escaped()
    {
        using var client = Client();
        await client.OptimizeAsync(new FileInput { Bytes = [1], Name = "a\"b\r\nc.png" });
        var body = Encoding.UTF8.GetString(Stub.Calls[0].Body);
        Assert.Contains("filename=a%22b%0D%0Ac.png;", body);
    }

    [Fact]
    public async Task An_option_of_the_other_operation_is_refused()
    {
        using var client = Client();
        var options = new[]
        {
            new ManyOptions { Width = 10 },
            new ManyOptions { Operation = "resize", Width = 10, MaxWidth = 10 },
        };
        foreach (var option in options)
        {
            await Assert.ThrowsAsync<ArgumentException>(
                async () => await client.ProcessManyAsync([Image()], option).ToListAsync());
        }
        Assert.Empty(Stub.Calls);
    }

    [Fact]
    public void The_key_is_never_printed()
    {
        using var client = Client();
        Assert.DoesNotContain("test-key", client.ToString());
        Assert.DoesNotContain("test-key", System.Text.Json.JsonSerializer.Serialize(client));
    }
}
