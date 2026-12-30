using Shrinkee;

using var client = new ShrinkeeClient(Environment.GetEnvironmentVariable("SHRINKEE_API_KEY") ?? "");

var photo = new FileInput { Path = "photo.jpg" };
var result = await client.OptimizeAsync(photo, new ProcessOptions { Format = "webp" });
await File.WriteAllBytesAsync("photo.webp", result.Data);

var before = new FileInfo("photo.jpg").Length;
Console.WriteLine($"photo.jpg {before} bytes -> photo.webp {result.Data.Length} bytes");
