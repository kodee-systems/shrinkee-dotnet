using Shrinkee;

using var client = new ShrinkeeClient(Environment.GetEnvironmentVariable("SHRINKEE_API_KEY") ?? "");

var files = Directory.EnumerateFiles("photos").Select(path => new FileInput { Path = path });
Directory.CreateDirectory("optimized");

var options = new ManyOptions { Format = "webp", Quality = 80, Concurrency = 8 };
await foreach (var item in client.ProcessManyAsync(files, options))
{
    if (item.Result is { } image)
    {
        var name = Path.GetFileNameWithoutExtension(item.Id);
        await File.WriteAllBytesAsync($"optimized/{name}.webp", image.Data);
    }
    else
    {
        Console.Error.WriteLine($"{item.Id}: {item.Error?.Code} {item.Error?.Message}");
    }
}
