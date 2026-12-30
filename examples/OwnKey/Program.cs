using Shrinkee;

using var client = new ShrinkeeClient(Environment.GetEnvironmentVariable("SHRINKEE_API_KEY") ?? "");

var options = new ProcessOptions { Format = "webp", IdempotencyKey = "product-1042-main" };

await client.OptimizeAsync(new FileInput { Path = "photo.jpg" }, options);
