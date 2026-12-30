using Shrinkee;

using var client = new ShrinkeeClient(Environment.GetEnvironmentVariable("SHRINKEE_API_KEY") ?? "");

var file = new FileInput { Path = "photo.jpg" };
var result = await client.ResizeAsync(file, new ResizeOptions { Width = 400, Height = 400, Format = "webp" });
await File.WriteAllBytesAsync("thumb.webp", result.Data);
