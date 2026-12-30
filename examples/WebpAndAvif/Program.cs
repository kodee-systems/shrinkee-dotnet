using Shrinkee;

using var client = new ShrinkeeClient(Environment.GetEnvironmentVariable("SHRINKEE_API_KEY") ?? "");

foreach (var format in new[] { "webp", "avif" })
{
    var file = new FileInput { Path = "photo.jpg" };
    var result = await client.OptimizeAsync(file, new ProcessOptions { Format = format });
    await File.WriteAllBytesAsync($"photo.{format}", result.Data);
}
