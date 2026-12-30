using Shrinkee;

using var client = new ShrinkeeClient(Environment.GetEnvironmentVariable("SHRINKEE_API_KEY") ?? "");

foreach (var width in new[] { 400, 800, 1600 })
{
    var file = new FileInput { Path = "photo.jpg" };
    var result = await client.ResizeAsync(file, new ResizeOptions { Width = width, Format = "webp" });
    await File.WriteAllBytesAsync($"photo-{width}.webp", result.Data);
}
