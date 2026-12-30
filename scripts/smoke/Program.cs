using Shrinkee;

var key = Environment.GetEnvironmentVariable("SHRINKEE_API_KEY");
if (string.IsNullOrWhiteSpace(key))
{
    Console.Error.WriteLine("SHRINKEE_API_KEY is not set");
    return 1;
}

var fixture = Path.Combine(AppContext.BaseDirectory, "fixtures", "sample-400x300.png");
if (!File.Exists(fixture))
{
    Console.Error.WriteLine($"missing fixture {fixture}");
    return 1;
}

using var client = new ShrinkeeClient(key);
try
{
    var identity = await client.WhoamiAsync();
    Console.WriteLine($"whoami workspace={identity.WorkspaceName}");
    var photo = new FileInput { Path = fixture };
    var optimized = await client.OptimizeAsync(photo, new ProcessOptions { Format = "jpeg", Quality = 75 });
    var (width, height) = Dimensions(optimized.Data);
    Console.WriteLine($"optimize {width}x{height} {optimized.Data.Length} bytes {optimized.ContentType}");
    var box = new ResizeOptions { Width = 200, Height = 150, ResizeMode = "fit", Format = "jpeg" };
    var resized = await client.ResizeAsync(photo, box);
    (width, height) = Dimensions(resized.Data);
    Console.WriteLine($"resize {width}x{height} {resized.Data.Length} bytes {resized.ContentType}");
    var directory = Directory.CreateTempSubdirectory("shrinkee-smoke-");
    var paths = new[] { "a.png", "b.png", "c.png" }.Select(name =>
    {
        var dest = Path.Combine(directory.FullName, name);
        File.Copy(fixture, dest);
        return new FileInput { Path = dest };
    });
    var options = new ManyOptions { Operation = "optimize", Format = "jpeg", Quality = 75 };
    await foreach (var item in client.ProcessManyAsync(paths, options))
    {
        if (!item.Ok) throw item.Error;
        (width, height) = Dimensions(item.Result.Data);
        var image = item.Result;
        var name = Path.GetFileName(item.Id);
        Console.WriteLine($"processMany {name} {width}x{height} {image.Data.Length} bytes {image.ContentType}");
    }
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine(ex.Message);
    return 1;
}

static (int Width, int Height) Dimensions(byte[] data)
{
    if (data.Length >= 24 && data[0] == 0x89 && data[1] == (byte)'P')
        return (ReadInt(data, 16), ReadInt(data, 20));
    if (data.Length > 2 && data[0] == 0xFF && data[1] == 0xD8)
    {
        var i = 2;
        while (i + 8 < data.Length)
        {
            if (data[i] != 0xFF) break;
            while (i < data.Length && data[i] == 0xFF) i++;
            if (i >= data.Length) break;
            var marker = data[i++];
            if (marker is 0xD8 or 0xD9 or >= 0xD0 and <= 0xD7) continue;
            if (i + 2 > data.Length) break;
            var length = (data[i] << 8) + data[i + 1];
            if (marker is 0xC0 or 0xC1 or 0xC2 && i + 7 <= data.Length)
                return ((data[i + 5] << 8) + data[i + 6], (data[i + 3] << 8) + data[i + 4]);
            i += length;
        }
    }
    throw new InvalidOperationException("response is not a PNG or JPEG");
}

static int ReadInt(byte[] data, int offset) =>
    System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(offset));
