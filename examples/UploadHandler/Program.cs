using Shrinkee;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(kestrel => kestrel.Limits.MaxRequestBodySize = 51 * 1024 * 1024);
builder.Services.AddSingleton(new ShrinkeeClient(builder.Configuration["SHRINKEE_API_KEY"] ?? ""));
var app = builder.Build();
app.MapPost("/upload", async (IFormFile image, ShrinkeeClient client, ILogger<Program> logger) =>
{
    await using var stream = image.OpenReadStream();
    try
    {
        var file = new FileInput { Stream = stream };
        var result = await client.OptimizeAsync(file, new ProcessOptions { Format = "webp" });
        return Results.File(result.Data, result.ContentType);
    }
    catch (ShrinkeeException error)
    {
        logger.LogError(error, "{Status} {Code}", error.Status, error.Code);
        var status = error.Status is 413 or 422 ? error.Status : 502;
        return Results.Json(new { error = "The image could not be processed" }, statusCode: status);
    }
}).DisableAntiforgery();
app.Run();
