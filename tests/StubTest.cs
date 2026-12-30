namespace Shrinkee.Tests;

/// <summary>A test with its own stub of the API.</summary>
public abstract class StubTest : IDisposable
{
    private protected Stub Stub { get; } = new();

    public void Dispose() => Stub.Dispose();

    private protected ShrinkeeClient Client() =>
        new("test-key", new ShrinkeeClientOptions { BaseUrl = Stub.BaseUrl, Timeout = TimeSpan.FromSeconds(10) });

    private protected static FileInput Image(string content = "img") =>
        new() { Bytes = System.Text.Encoding.UTF8.GetBytes(content) };
}
