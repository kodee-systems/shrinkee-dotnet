using Shrinkee;

using var client = new ShrinkeeClient(Environment.GetEnvironmentVariable("SHRINKEE_API_KEY") ?? "");

var result = await client.OptimizeAsync(new FileInput { Path = "logo.png" });
if (result.OriginalKept)
{
    Console.WriteLine("Already as small as it gets, not billed");
}
else
{
    await File.WriteAllBytesAsync("logo.png", result.Data);
}
