using Shrinkee;

using var client = new ShrinkeeClient(Environment.GetEnvironmentVariable("SHRINKEE_API_KEY") ?? "");

try
{
    await client.OptimizeAsync(new FileInput { Path = "photo.jpg" }, new ProcessOptions { Format = "webp" });
}
catch (ShrinkeeException error) when (error.Status == 402)
{
    Console.Error.WriteLine("API billing or a card is needed: https://shrinkee.com/dashboard/billing");
}
catch (ShrinkeeException error)
{
    Console.Error.WriteLine($"{error.Status} {error.Code}: {error.Message} (request {error.RequestId})");
}
