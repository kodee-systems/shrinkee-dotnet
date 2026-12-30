using Shrinkee;

using var client = new ShrinkeeClient(Environment.GetEnvironmentVariable("SHRINKEE_API_KEY") ?? "");

using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(20)); // retries included

var file = new FileInput { Path = "photo.jpg" };
var result = await client.OptimizeAsync(file, new ProcessOptions { Format = "webp" }, limit.Token);

await File.WriteAllBytesAsync("photo.webp", result.Data);
