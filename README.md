![Shrinkee](https://raw.githubusercontent.com/kodee-systems/shrinkee-dotnet/main/assets/readme-header-1280x320.png)

# Shrinkee .NET SDK

[![NuGet](https://img.shields.io/nuget/v/Shrinkee)](https://www.nuget.org/packages/Shrinkee) [![CI](https://github.com/kodee-systems/shrinkee-dotnet/actions/workflows/ci.yml/badge.svg)](https://github.com/kodee-systems/shrinkee-dotnet/actions/workflows/ci.yml) [![.NET 8+](https://img.shields.io/badge/.NET-8%2B-512BD4)](https://dotnet.microsoft.com) [![License: MIT](https://img.shields.io/badge/license-MIT-blue)](https://github.com/kodee-systems/shrinkee-dotnet/blob/main/LICENSE)

Use the [Shrinkee](https://shrinkee.com) API from .NET to compress, convert, and resize images. Send JPEG, PNG, WebP, AVIF, JPEG XL, HEIC, TIFF, or GIF. Get back an optimized JPEG, PNG, WebP, AVIF, or JPEG XL. Processing runs on Shrinkee's servers, so you don't have to run or scale it yourself.

- **No image libraries to install.** HEIC, AVIF, and JPEG XL work without native codecs on your machine.
- **No gain, no charge.** When the format and the dimensions stay the same and the image can't get smaller, you get the original back and it isn't billed.
- **Safe retries.** Server-busy responses and network errors are retried automatically, and the same job isn't billed twice.
- **Whole folders.** `ProcessManyAsync` processes up to 16 images at a time and yields each result as soon as it's ready.
- **No other packages.** Async from end to end, with `CancellationToken` everywhere.

.NET 8 or newer.

## Quickstart

1. Create a key at [shrinkee.com/dashboard/api](https://shrinkee.com/dashboard/api). 100 images a month free, no card. After that from 5 USD a month, 2.95 USD per 1,000 images ([Pricing](#pricing)).
2. Set the environment variable `SHRINKEE_API_KEY`: `export SHRINKEE_API_KEY="..."` on macOS and Linux, `$env:SHRINKEE_API_KEY = "..."` in PowerShell.
3. Install the package and put a `photo.jpg` in the project folder.

```bash
dotnet new console -o app && cd app
dotnet add package Shrinkee
```

Save this as `Program.cs` and run it with `dotnet run`:

```csharp
using Shrinkee;

using var client = new ShrinkeeClient(Environment.GetEnvironmentVariable("SHRINKEE_API_KEY") ?? "");

var photo = new FileInput { Path = "photo.jpg" };
var result = await client.OptimizeAsync(photo, new ProcessOptions { Format = "webp" });
await File.WriteAllBytesAsync("photo.webp", result.Data);

var before = new FileInfo("photo.jpg").Length;
Console.WriteLine($"photo.jpg {before} bytes -> photo.webp {result.Data.Length} bytes");
```

It writes `photo.webp` and prints both sizes.

## Common tasks

These snippets use the `client` from the quickstart. Imports are omitted for brevity. Complete programs are in [`examples/`](https://github.com/kodee-systems/shrinkee-dotnet/tree/main/examples).

### Convert HEIC photos to JPEG

Convert iPhone photos to JPEG for wider compatibility.

```csharp
var file = new FileInput { Path = "IMG_0042.heic" };
var result = await client.OptimizeAsync(file, new ProcessOptions { Format = "jpeg", Quality = 80 });
await File.WriteAllBytesAsync("IMG_0042.jpg", result.Data);
```

### Make WebP and AVIF

Create both formats from the same image.

```csharp
foreach (var format in new[] { "webp", "avif" })
{
    var file = new FileInput { Path = "photo.jpg" };
    var result = await client.OptimizeAsync(file, new ProcessOptions { Format = format });
    await File.WriteAllBytesAsync($"photo.{format}", result.Data);
}
```

### Make a thumbnail

The image fits inside the box and keeps its proportions. Nothing is cropped or enlarged.

```csharp
var file = new FileInput { Path = "photo.jpg" };
var result = await client.ResizeAsync(file, new ResizeOptions { Width = 400, Height = 400, Format = "webp" });
await File.WriteAllBytesAsync("thumb.webp", result.Data);
```

### Make sizes for `srcset`

If you set only the width, the height is calculated to keep the proportions. Each size is billed as one image.

```csharp
foreach (var width in new[] { 400, 800, 1600 })
{
    var file = new FileInput { Path = "photo.jpg" };
    var result = await client.ResizeAsync(file, new ResizeOptions { Width = width, Format = "webp" });
    await File.WriteAllBytesAsync($"photo-{width}.webp", result.Data);
}
```

### Shrink without changing the format

Omit `Format` to keep the format of a JPEG, PNG, WebP, AVIF, or JPEG XL. HEIC, TIFF, and GIF become JPEG.

```csharp
var result = await client.OptimizeAsync(new FileInput { Path = "logo.png" });
if (result.OriginalKept)
{
    Console.WriteLine("Already as small as it gets, not billed");
}
else
{
    await File.WriteAllBytesAsync("logo.png", result.Data);
}
```

### Work with bytes instead of files

Use this when the image is already in memory, for example after an upload or a download from object storage.

```csharp
var data = await File.ReadAllBytesAsync("photo.jpg");
var file = new FileInput { Bytes = data }; // or { Stream = stream }
var result = await client.OptimizeAsync(file, new ProcessOptions { Format = "webp" });

Console.WriteLine($"{result.Data.Length} {result.ContentType}"); // byte[], "image/webp"
```

### Process a whole folder

A failed image doesn't stop the others. Only a 401, 402, or 403, or `DAILY_CAP_REACHED` stops the run.

```csharp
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
```

Files that differ only in the extension get the same output name here, so add something to the name if your folder has such pairs.

### Optimize uploads

A handler for ASP.NET Core. It returns 413 or 422 when the API rejects the image and 502 for any other error, and logs the details on the server.

In a new project: `dotnet new web -o app && cd app && dotnet add package Shrinkee`

```csharp
builder.WebHost.ConfigureKestrel(kestrel => kestrel.Limits.MaxRequestBodySize = 51 * 1024 * 1024);
builder.Services.AddSingleton(new ShrinkeeClient(builder.Configuration["SHRINKEE_API_KEY"] ?? ""));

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
```

Kestrel accepts about 30 MB by default, so the limit is raised here. `DisableAntiforgery` fits an API without cookies. A site with signed-in users keeps the antiforgery check on.

This is a minimal example. Anyone who can reach the endpoint can use up your API budget. Before you make it public, require a sign-in or add rate limiting. Each image is held in memory while it is processed, so also limit how many uploads run at once.

### Handle errors

The SDK throws API errors as `ShrinkeeException`.

```csharp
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
```

### Set a time limit or cancel

The default timeout for one attempt is 60 seconds.

```csharp
using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(20)); // retries included

var file = new FileInput { Path = "photo.jpg" };
var result = await client.OptimizeAsync(file, new ProcessOptions { Format = "webp" }, limit.Token);
```

`Timeout` on the client limits one attempt. Every method takes a `CancellationToken`, `ProcessManyAsync` too.

## API

### Client

To set your own values, create the client like this instead of the client above.

```csharp
using var client = new ShrinkeeClient(apiKey, new ShrinkeeClientOptions
{
    Timeout = TimeSpan.FromSeconds(60), // one attempt
    MaxRetries = 2, // extra attempts; without it ProcessManyAsync uses 5
});
```

### Methods

| Method | Returns | What it does |
| --- | --- | --- |
| `OptimizeAsync(file, ProcessOptions?, CancellationToken)` | `Task<ImageResult>` | Compress an image, or convert it to another format |
| `ProcessAsync(file, ProcessOptions?, CancellationToken)` | `Task<ImageResult>` | The same as `OptimizeAsync` |
| `ResizeAsync(file, ResizeOptions, CancellationToken)` | `Task<ImageResult>` | Resize an image, and optionally convert it |
| `ProcessManyAsync(files, ManyOptions?, CancellationToken)` | `IAsyncEnumerable<FileResult>` | Process many images, one request each. Results arrive in the order they finish |
| `WhoamiAsync(CancellationToken)` | `Task<Whoami>` | Show which workspace the key belongs to. A quick way to test a key |

`file` is `new FileInput { Path = ... }`, `{ Bytes = ... }`, or `{ Stream = ... }`.

### Options

| Option | Used by | Meaning |
| --- | --- | --- |
| `Format` | all | `webp`, `avif`, `jpeg`, `png`, or `jxl`. Default: the input format; HEIC, TIFF, and GIF become JPEG |
| `Quality` | all | 1 to 100, default 75. PNG is lossless and ignores it. JPEG XL is lossless at 100 |
| `MaxWidth`, `MaxHeight` | `OptimizeAsync` | Maximum width and height in pixels. An image already within both limits isn't resized |
| `Width`, `Height` | `ResizeAsync` | Target size in pixels. At least one is required |
| `ResizeMode` | `ResizeAsync` | `fit` (default) keeps the image inside the box. `cover` fills the box, so one side can be longer than requested |
| `IdempotencyKey` | single calls | Your own key for this job, 8 to 128 characters. Default: a new key for each call |

`contain` and `inside` do the same as `fit`; `outside` does the same as `cover`. No mode crops the image.

### Result

| Field | Type | Meaning |
| --- | --- | --- |
| `Data` | `byte[]` | The image |
| `ContentType` | `string` | For example `image/webp` |
| `OriginalKept` | `bool` | `true` when the original came back and was not billed |
| `RequestId` | `string?` | Include it when you contact support |

Each `FileResult` has `Id`, `Ok`, `Result` and `Error`. `Id` is the path, or your own from `FileInput { Id = ... }`. Set `OnResult` to a function that is called with each item as well, for example to show progress.

### Errors

`ShrinkeeException` has `Status`, `Code`, `Message`, `Details`, `RetryAfter`, and `RequestId`. The most common errors:

| Status | Code | Why | What to do |
| --- | --- | --- | --- |
| 401 | `E_AUTH_INVALID_API_KEY`, `MISSING_API_KEY` | The key is wrong, revoked, or empty | Check `SHRINKEE_API_KEY` |
| 402 | `API_FREE_LIMIT_REACHED` | The 100 free images of the month are used | [Turn on API billing](https://shrinkee.com/dashboard/api), or wait for the next month |
| 402 | `API_SUBSCRIPTION_REQUIRED` | The workspace has no API billing and no free images | [Turn it on](https://shrinkee.com/dashboard/api) |
| 403 | `API_EMAIL_NOT_CONFIRMED` | Free images wait for the e-mail address to be confirmed | [Send the mail again](https://shrinkee.com/dashboard/api) |
| 402 | `PAYMENT_METHOD_REQUIRED` | There is no card on file | [Add one](https://shrinkee.com/dashboard/billing) |
| 409 | `IDEMPOTENCY_KEY_REUSED` | You already used this key for a different file or different options | Use a new key |
| 413 | `HTTP_LIMIT_EXCEEDED` | The file or its dimensions are too large | See [Limits](#limits) |
| 422 | `HTTP_DECODE_FAILED`, `HTTP_INVALID_IMAGE` | The file isn't an image we can read | Check the file |
| 429 | `SERVER_BUSY`, `MINUTE_CAP_REACHED`, `HOURLY_CAP_REACHED` | The service is busy, or the workspace reached its limit per minute or hour | Retried for you |
| 429 | `DAILY_CAP_REACHED` | The workspace reached its daily image limit | Try again after midnight UTC |
| 503 | `TIME_LIMIT`, `HTTP_INTERNAL` | Processing took too long, or the service had a problem | Retried for you |
| 0 | `NETWORK_ERROR` | No response arrived, or the time limit was reached | Retried for you |
| — | `ABORTED_AFTER_FATAL` | `ProcessManyAsync` stopped before it started this file, because an earlier error affects every file | Fix that error, then process this file again |

All codes: [error reference](https://shrinkee.com/docs/errors).

## Retries and billing

- HTTP 429, HTTP 503, and network errors are retried: up to 2 more times for a single call, and up to 5 more times per file in `ProcessManyAsync`. If the API sends `Retry-After`, the SDK waits that long. `WhoamiAsync` is never retried.
- Every call has an `Idempotency-Key`, and its retries reuse it. That's why the same job isn't billed twice.
- The API remembers an `Idempotency-Key` for 7 days. Within that time, repeating a call with the same key, file, and options counts as the same job and isn't billed again. Reusing the key with a different file or different options returns 409.
- Set your own key if your program might repeat the whole job, for example after a restart:

```csharp
var options = new ProcessOptions { Format = "webp", IdempotencyKey = "product-1042-main" };
```

- You pay only when an image gets smaller, is converted, or is resized. Failed images and returned originals are free.
- `ProcessManyAsync` doesn't start new files after a 401, 402, or 403, or `DAILY_CAP_REACHED`. The remaining files come back with the code `ABORTED_AFTER_FATAL` and aren't billed.

## Limits

| Limit | Value |
| --- | --- |
| File | 50 MiB |
| Dimensions | 33,554,432 pixels in total (about 5800 × 5800), 16,384 pixels per side |
| Processing time | 30 seconds per image |
| `ProcessManyAsync` concurrency | 1 to 16, default 4 |
| Images per workspace | 10,000 per minute, 100,000 per hour, 1,000,000 per day |

iPhone photos of 12 or 24 megapixels fit. A 48-megapixel photo is too large and isn't billed. For a GIF, only the first frame is used. See all [limits](https://shrinkee.com/docs/api/limits).

## Pricing

100 images a month free, no card. After that from 5 USD a month, 2.95 USD per 1,000 images. Prices are graduated. A payment card is needed only for API billing. Details on [shrinkee.com/pricing](https://shrinkee.com/pricing).

## Help

- **Documentation:** [.NET](https://shrinkee.com/docs/sdk/csharp), [API reference](https://shrinkee.com/docs/api), [changelog](https://github.com/kodee-systems/shrinkee-dotnet/blob/main/CHANGELOG.md)
- **Bugs in this SDK:** [open an issue](https://github.com/kodee-systems/shrinkee-dotnet/issues) and include the request ID. Never post your API key.
- **Account and billing:** [support@shrinkee.com](mailto:support@shrinkee.com)
- **Security problems:** follow [SECURITY.md](https://github.com/kodee-systems/shrinkee-dotnet/blob/main/SECURITY.md). Don't report them in a public issue.
- **Contributing:** see [CONTRIBUTING.md](https://github.com/kodee-systems/shrinkee-dotnet/blob/main/CONTRIBUTING.md)

## License

[MIT](https://github.com/kodee-systems/shrinkee-dotnet/blob/main/LICENSE). Shrinkee is developed by [Kodee](https://www.kodeedev.com).
