using System.Globalization;
using System.Net.Http.Headers;

namespace Shrinkee;

/// <summary>The endpoint and the form fields of one image job, checked before anything is sent.</summary>
internal sealed class ImageRequest
{
    private readonly Dictionary<string, string> _fields = new();

    private ImageRequest(string path) => Path = path;

    public string Path { get; }

    public static ImageRequest Process(string path, ProcessOptions options)
    {
        var request = new ImageRequest(path);
        request.AddFormat(options.Format);
        request.AddQuality(options.Quality);
        request.AddPositive("max_width", options.MaxWidth);
        request.AddPositive("max_height", options.MaxHeight);
        return request;
    }

    public static ImageRequest Resize(ResizeOptions options)
    {
        if (options.Width is null && options.Height is null)
            throw ApiErrors.InvalidRequest("resize requires width or height");
        var request = new ImageRequest("/v1/resize");
        request.AddPositive("width", options.Width);
        request.AddPositive("height", options.Height);
        request.AddChoice(
            "resize_mode",
            options.ResizeMode,
            ["fit", "cover", "contain", "inside", "outside"],
            "resize_mode must be fit, cover, contain, inside or outside");
        request.AddFormat(options.Format);
        request.AddQuality(options.Quality);
        return request;
    }

    public MultipartFormDataContent ToContent(ImageFile image)
    {
        var file = new ByteArrayContent(image.Data);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        var form = new MultipartFormDataContent { { file, "file", Escape(image.Name) } };
        foreach (var (name, value) in _fields)
            form.Add(new StringContent(value), name);
        return form;
    }

    // A quote or a line break would end the header value early.
    private static string Escape(string name) =>
        name.Replace("\"", "%22").Replace("\r", "%0D").Replace("\n", "%0A");

    private void AddFormat(string? format) => AddChoice(
        "format",
        format,
        ["webp", "avif", "jpeg", "png", "jxl"],
        "format must be webp, avif, jpeg, png or jxl");

    private void AddChoice(string name, string? value, string[] allowed, string message)
    {
        if (string.IsNullOrEmpty(value)) return;
        if (!allowed.Contains(value)) throw ApiErrors.InvalidRequest(message);
        _fields[name] = value;
    }

    private void AddQuality(int? quality)
    {
        if (quality is < 1 or > 100) throw ApiErrors.InvalidRequest("quality must be an integer from 1 to 100");
        Add("quality", quality);
    }

    private void AddPositive(string name, int? value)
    {
        if (value < 1) throw ApiErrors.InvalidRequest($"{name} must be a positive integer");
        Add(name, value);
    }

    private void Add(string name, int? value)
    {
        if (value is int number) _fields[name] = number.ToString(CultureInfo.InvariantCulture);
    }
}
