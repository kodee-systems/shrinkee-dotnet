using System.Text;
using System.Text.Json;
using Xunit;

namespace Shrinkee.Tests;

public sealed class RequestTests : StubTest
{
    [Fact]
    public async Task Process_and_resize_encode_fields()
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(dir.FullName, "photo.png");
            await File.WriteAllBytesAsync(path, "png-bytes"u8.ToArray());
            using var client = Client();
            var options = new ProcessOptions { Format = "webp", Quality = 80, MaxWidth = 640, MaxHeight = 480 };
            var processed = await client.ProcessAsync(new FileInput { Path = path }, options);
            Assert.Equal("ok-image"u8.ToArray(), processed.Data);
            Assert.Equal("image/webp", processed.ContentType);
            Assert.Equal("req_test", processed.RequestId);
            Assert.False(processed.OriginalKept);
            await using var stream = new MemoryStream("stream-bytes"u8.ToArray());
            var box = new ResizeOptions
            {
                Width = 320,
                Height = 240,
                ResizeMode = "cover",
                Format = "jpeg",
                Quality = 70,
            };
            await client.ResizeAsync(new FileInput { Stream = stream }, box);
            Assert.Equal("/v1/process", Stub.Calls[0].Path);
            Assert.Equal("/v1/resize", Stub.Calls[1].Path);
            var process = Form.Parse(Stub.Calls[0]);
            Assert.Equal("png-bytes", Encoding.UTF8.GetString(process.Files[0]));
            Assert.Equal("webp", process.Fields["format"]);
            Assert.Equal("80", process.Fields["quality"]);
            Assert.Equal("640", process.Fields["max_width"]);
            var resize = Form.Parse(Stub.Calls[1]);
            Assert.Equal("stream-bytes", Encoding.UTF8.GetString(resize.Files[0]));
            Assert.Equal("cover", resize.Fields["resize_mode"]);
            Assert.Equal("jpeg", resize.Fields["format"]);
            Assert.DoesNotContain("without_enlargement", resize.Names);
            Assert.All(Stub.Calls, call => Assert.Equal("Bearer test-key", call.Authorization));
        }
        finally { dir.Delete(true); }
    }

    [Fact]
    public async Task Format_jxl_and_bytes_are_accepted()
    {
        using var client = Client();
        await client.OptimizeAsync(Image("raw-bytes"), new ProcessOptions { Format = "jxl", Quality = 75 });
        Assert.Equal("/v1/optimize", Stub.Calls[0].Path);
        var form = Form.Parse(Stub.Calls[0]);
        Assert.Equal("jxl", form.Fields["format"]);
        Assert.Equal("raw-bytes", Encoding.UTF8.GetString(form.Files[0]));
    }

    [Fact]
    public async Task Quality_bounds()
    {
        using var client = Client();
        foreach (var bad in new[] { 0, 101 })
        {
            var options = new ProcessOptions { Quality = bad };
            var error = await Assert.ThrowsAsync<ShrinkeeException>(() => client.ProcessAsync(Image(), options));
            Assert.Equal("INVALID_REQUEST", error.Code);
        }
        Assert.Empty(Stub.Calls);
        await client.ProcessAsync(Image(), new ProcessOptions { Quality = 1 });
        await client.ProcessAsync(Image(), new ProcessOptions { Quality = 100 });
        Assert.Equal("1", Form.Parse(Stub.Calls[0]).Fields["quality"]);
        Assert.Equal("100", Form.Parse(Stub.Calls[1]).Fields["quality"]);
    }

    [Fact]
    public async Task OriginalKept_header()
    {
        Stub.Fn = _ => new StubReply(200, "png-bytes"u8.ToArray(), null, "req_kept", "original-kept");
        using var client = Client();
        var result = await client.ProcessAsync(new FileInput { Bytes = "png-bytes"u8.ToArray() });
        Assert.True(result.OriginalKept);
        Assert.Equal("image/webp", result.ContentType);
        Assert.Equal("png-bytes"u8.ToArray(), result.Data);
    }

    [Fact]
    public async Task Whoami_returns_workspace_name()
    {
        var body = JsonSerializer.Serialize(new
        {
            userId = "user_1",
            apiKeyId = "key_1",
            accountId = "acct_1",
            organization = "Kodee",
            workspaceId = "ws_1",
            workspaceName = "Acme",
        });
        Stub.Fn = _ => new StubReply(200, Encoding.UTF8.GetBytes(body));
        using var client = Client();
        var identity = await client.WhoamiAsync();
        Assert.Equal("Acme", identity.WorkspaceName);
        Assert.Equal("ws_1", identity.WorkspaceId);
        Assert.Equal("GET", Stub.Calls[0].Method);
        Assert.Equal("/v1/whoami", Stub.Calls[0].Path);
        Assert.True(string.IsNullOrEmpty(Stub.Calls[0].IdempotencyKey));
    }

    [Fact]
    public async Task Error_envelope_is_parsed()
    {
        var details = new { reason = "header" };
        var body = JsonSerializer.Serialize(
            new { error = new { code = "HTTP_INVALID_IMAGE", message = "not an image", details } });
        Stub.Fn = _ => new StubReply(422, Encoding.UTF8.GetBytes(body), "3", "req_9");
        using var client = Client();
        var error = await Assert.ThrowsAsync<ShrinkeeException>(() => client.ProcessAsync(Image()));
        Assert.Equal(422, error.Status);
        Assert.Equal("HTTP_INVALID_IMAGE", error.Code);
        Assert.Equal("not an image", error.Message);
        Assert.Equal("header", error.Details["reason"]);
        Assert.Equal("req_9", error.RequestId);
        Assert.Equal(3, error.RetryAfter);
    }
}
