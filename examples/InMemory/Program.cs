using Shrinkee;

using var client = new ShrinkeeClient(Environment.GetEnvironmentVariable("SHRINKEE_API_KEY") ?? "");

var data = await File.ReadAllBytesAsync("photo.jpg");
var file = new FileInput { Bytes = data }; // or { Stream = stream }
var result = await client.OptimizeAsync(file, new ProcessOptions { Format = "webp" });

Console.WriteLine($"{result.Data.Length} {result.ContentType}"); // byte[], "image/webp"
