using Shrinkee;

using var client = new ShrinkeeClient(Environment.GetEnvironmentVariable("SHRINKEE_API_KEY") ?? "");

var file = new FileInput { Path = "IMG_0042.heic" };
var result = await client.OptimizeAsync(file, new ProcessOptions { Format = "jpeg", Quality = 80 });
await File.WriteAllBytesAsync("IMG_0042.jpg", result.Data);
