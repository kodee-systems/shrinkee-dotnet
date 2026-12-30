using Shrinkee;

var apiKey = Environment.GetEnvironmentVariable("SHRINKEE_API_KEY") ?? "";
using var client = new ShrinkeeClient(apiKey, new ShrinkeeClientOptions
{
    Timeout = TimeSpan.FromSeconds(60), // one attempt
    MaxRetries = 2, // extra attempts; without it ProcessManyAsync uses 5
});

Console.WriteLine((await client.WhoamiAsync()).WorkspaceName);
